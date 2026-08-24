using UnityEngine;
using System;
using S7.Net;

// Volvemos a las lecturas/escrituras simples (plc.Read / plc.Write), que ya sabemos que sí existen en tu librería, solo que ahora corren con throttle

public class Banda_Transportadora : MonoBehaviour
{
    private Plc plc;

    [Header("Configuración de Red (PLC)")]
    public string ipPLC = "127.0.0.1";

    [Header("Parámetros de la Banda")]
    public float velocidad = 10f;
    public float moverX = 2f;
    public float moverZ = 0f;
    public bool banda_encendida = false;



    // Ahora la comunicación real con el PLC ocurre como máximo cada
    // "intervaloComunicacion" segundos. Es de sobra para un ciclo que se
    // mide en segundos, y baja el tráfico de red en más del 90%.
    [Header("Frecuencia de comunicación con el PLC")]
    public float intervaloComunicacion = 0.1f; // 10 veces por segundo
    private float temporizadorComunicacion = 0f;
    // --------------------------------------------------------------------

    [Header("Base de Datos Local (Sincronizada con el PLC)")]
    // Lecturas del PLC
    [HideInInspector] public bool motorTorre;
    [HideInInspector] public bool pistonSoporte;
    [HideInInspector] public bool motorHusillo;
    [HideInInspector] public bool resetCaja;
    // NUEVO: "Bandera 2" (%M0.1) — se enciende justo cuando termina el
    // primer TON de 5 segundos. La necesita ProcesoTorre.cs para disparar
    // el efecto de corte en el momento correcto (no cuando el soporte
    // apenas llega abajo, que es un instante distinto).
    [HideInInspector] public bool bandera2;

    // Escrituras hacia el PLC
    public bool sensorPieza = false;
    [HideInInspector] public bool sensorTorreLlegada;
    [HideInInspector] public bool sensorSoporteAbajo;
    [HideInInspector] public bool sensorSoporteArriba;

    private Material banda_material;

    void Start()
    {
        banda_material = GetComponent<Renderer>().material;

        // Estado inicial
        banda_encendida = false;
        sensorPieza = false;

        ConectarPLC();
    }

    void ConectarPLC()
    {
        try
        {
            plc = new Plc(CpuType.S71200, ipPLC, 0, 1);
            plc.Open();
            if (plc.IsConnected)
            {
                Debug.Log("¡Conexión exitosa con el PLC!");
            }
        }
        catch (Exception e)
        {
            Debug.LogError("Error de Red al conectar PLC: " + e.Message);
        }
    }

    void Update()
    {
        // 1. SI NO HAY CONEXIÓN, DETENER TODO
        if (plc == null || !plc.IsConnected)
        {
            banda_encendida = false;
            return;
        }

        // 2. PRIORIDAD LOCAL INSTANTÁNEA (cada frame, no depende de la red)
        // Si el sensor físico de Unity ya tiene la caja encima, la banda se
        // apaga YA, sin esperar el próximo ciclo de comunicación con el PLC.
        if (sensorPieza)
        {
            banda_encendida = false;
        }

        // 3. COMUNICACIÓN CON EL PLC — CAMBIO: ya no es cada frame, es cada
        // "intervaloComunicacion" segundos (ver SincronizarConPLC más abajo).
        temporizadorComunicacion += Time.deltaTime;
        if (temporizadorComunicacion >= intervaloComunicacion)
        {
            temporizadorComunicacion = 0f;
            SincronizarConPLC();
        }

        // 4. ANIMACIÓN VISUAL DE TEXTURA (sin cambios, corre cada frame)
        if (banda_encendida && !sensorPieza && banda_material != null)
        {
            float offset = Time.time * velocidad * 0.1f;
            banda_material.mainTextureOffset = new Vector2(offset, 0);
        }
    }

    // NUEVO: toda la comunicación con el PLC vive ahora en un solo método,
    // que se llama con el throttle de arriba en vez de en cada Update().
    void SincronizarConPLC()
    {
        // --- LECTURA: mismas 5 llamadas de siempre, pero ahora agrupadas
        // aquí adentro y llamadas con throttle (cada intervaloComunicacion
        // segundos) en vez de en cada frame ---
        try
        {
            bool estadoPLC_Banda = Convert.ToBoolean(plc.Read("DB1.DBX0.0"));
            motorTorre = Convert.ToBoolean(plc.Read("DB1.DBX0.1"));
            pistonSoporte = Convert.ToBoolean(plc.Read("DB1.DBX0.2"));
            motorHusillo = Convert.ToBoolean(plc.Read("DB1.DBX0.3"));
            resetCaja = Convert.ToBoolean(plc.Read("DB1.DBX1.0"));
            bool bandera2Previo = bandera2;
            bandera2 = Convert.ToBoolean(plc.Read("M0.1")); // NUEVO

            // Diagnóstico temporal — si esto NUNCA aparece en la
            // consola durante un ciclo completo, la lectura de "M0.1" está
            // fallando silenciosamente (o el bit nunca llega a este punto
            // de la sincronización)
            if (bandera2 != bandera2Previo)
            {
                Debug.Log("Bandera2 (M0.1) leída del PLC, cambió a: " + bandera2);
            }

            // Misma prioridad local que antes: si sensorPieza está activo,
            // la banda se queda apagada aunque el PLC todavía diga true.
            banda_encendida = sensorPieza ? false : estadoPLC_Banda;
        }
        catch (Exception e)
        {
            // CAMBIO: antes era "catch { }" (silencioso). Si ves este error
            // seguido en la consola de Unity, ESA es tu causa raíz de
            // sincronización — no el ladder. Antes era invisible.
            Debug.LogError("Error leyendo DB1 del PLC: " + e.Message);
            banda_encendida = false;
        }

        // --- ESCRITURA: reporte de sensores de Unity hacia el PLC ---
        try
        {
            plc.Write("DB1.DBX0.4", sensorPieza);
            plc.Write("DB1.DBX0.5", sensorTorreLlegada);
            plc.Write("DB1.DBX0.6", sensorSoporteAbajo);
            plc.Write("DB1.DBX0.7", sensorSoporteArriba);
        }
        catch (Exception e)
        {
            // CAMBIO: mismo caso, antes silencioso.
            Debug.LogError("Error escribiendo sensores hacia el PLC: " + e.Message);
        }
    }

    // La detección real de la caja vive en Sensor_Zona.cs (un
    // GameObject aparte, "ZONA DE DETECCIÓN"), no en el OnTriggerEnter de
    // aquí abajo. Por eso ese script necesita una forma de avisarle al PLC
    // al instante — antes solo tocaba la variable local sensorPieza y
    // nunca escribía al PLC, así que el aviso dependía del throttle y
    // frecuentemente se perdía.
    public void NotificarSensorPieza(bool detectado)
    {
        sensorPieza = detectado;

        if (plc != null && plc.IsConnected)
        {
            try
            {
                plc.Write("DB1.DBX0.4", detectado);
            }
            catch (Exception e)
            {
                Debug.LogError("Error escribiendo sensorPieza desde Sensor_Zona: " + e.Message);
            }
        }
    }

    // --- DETECCIÓN DE LA CAJA EN EL SENSOR ---
    // NOTA: estos dos métodos probablemente nunca se disparan si no hay un
    // collider trigger directamente en este mismo GameObject — la
    // detección real está en Sensor_Zona.cs. Se dejan como respaldo inerte
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Pieza") || other.name.Contains("carton"))
        {
            sensorPieza = true;
            banda_encendida = false; // Paro físico/visual inmediato

            // CAMBIO (de vuelta): sensorPieza SÍ se manda al instante, sin
            // esperar el throttle. Si la caja entra y sale del sensor en
            // menos de intervaloComunicacion segundos (muy probable con el
            // impulso de la banda), el PLC nunca se enteraría del pulso y
            // la Network 4 (parar banda / avanzar torre) nunca se dispara
            // — eso es lo que estabas viendo. Los otros 3 sensores sí se
            // quedan sostenidos el tiempo suficiente, así que esos se
            // quedan en el ciclo con throttle.
            if (plc != null && plc.IsConnected)
            {
                try
                {
                    plc.Write("DB1.DBX0.4", true);
                }
                catch (Exception e)
                {
                    Debug.LogError("Error escribiendo sensorPieza (true): " + e.Message);
                }
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Pieza") || other.name.Contains("carton"))
        {
            sensorPieza = false;

            // Se manda al instante para que el PLC tenga el estado real lo antes posible.
            if (plc != null && plc.IsConnected)
            {
                try
                {
                    plc.Write("DB1.DBX0.4", false);
                }
                catch (Exception e)
                {
                    Debug.LogError("Error escribiendo sensorPieza (false): " + e.Message);
                }
            }
        }
    }

    public void ConfirmarResetCaja()
    {
        if (plc != null && plc.IsConnected)
        {
            try
            {
                plc.Write("DB1.DBX1.0", false);
            }
            catch (Exception e)
            {
                Debug.LogError("Error confirmando resetCaja: " + e.Message);
            }
        }
    }

    // --- FÍSICAS DE LA BANDA (sin cambios) ---
    void OnCollisionStay(Collision collision)
    {
        Rigidbody rb = collision.rigidbody;
        if (rb == null) return;

        rb.WakeUp();
        Vector3 direccion = new Vector3(-moverX, 0, moverZ).normalized;

        if (banda_encendida && !sensorPieza)
        {
            Vector3 velocidadObjetivo = direccion * velocidad;
            velocidadObjetivo.y = rb.velocity.y;
            rb.velocity = Vector3.Lerp(rb.velocity, velocidadObjetivo, Time.deltaTime * 10f);
        }
        else
        {
            Vector3 v = rb.velocity;
            v.x = Mathf.Lerp(v.x, 0, Time.deltaTime * 10f);
            v.z = Mathf.Lerp(v.z, 0, Time.deltaTime * 10f);
            rb.velocity = v;
        }
    }

    void OnDestroy()
    {
        if (plc != null && plc.IsConnected)
        {
            try { plc.Close(); }
            catch (Exception e) { Debug.LogError("Error cerrando conexión PLC: " + e.Message); }
        }
    }
}