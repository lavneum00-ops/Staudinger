using UnityEngine;

public class ProcesoTorre : MonoBehaviour
{
    [Header("Referencias Mecánicas")]
    public Transform torre;
    public Transform husillo;
    public Transform soporteHusillo;

    [Header("Velocidades")]
    public float velocidadTorre = 2f;
    public float velocidadVertical = 1f;
    public float velocidadHusillo = 500f;

    [Header("Conexión Máster")]
    public Banda_Transportadora scriptBandaMaster;

    [Header("Carrera de la Torre")]
    public float avanceTorreMax = 5f;

    [Header("Límites de Carrera del Soporte")]
    public float limiteYMinSoporte = 0.5f;
    public float limiteYMaxSoporte = 2f;

    [Header("Corte")]
    //  usas una textura suelta, no un Prefab, así que armamos el plano por código y
    // le pegamos esta textura encima. Arrástrala aquí en el Inspector.
    public Texture2D texturaCorte;
    public Transform herramienta;
    // Referencia directa y fija a la caja física (la misma que
    // ResetCajaPorTiempo.cs teletransporta una y otra vez — en esta escena
    // nunca hay más de una caja a la vez). Arrastra aquí el GameObject de
    // la caja en el Inspector. Reemplaza al "piezaActual" que dependía de
    // un OnTriggerStay que nunca se disparaba.
    public Transform caja;
    public bool yaSeMarco = false;
    [Tooltip("Tamaño del plano del corte (ancho, alto), en las unidades de tu escena.")]
    public Vector2 tamanoCorte = new Vector2(0.3f, 0.3f);
    [Tooltip("Desplazamiento del corte respecto al CENTRO de la caja. Arranca en (0,0,0) — a propósito, para que aparezca sobre la caja desde el primer intento. Súbele la Y poco a poco en Play Mode hasta que quede pegado a la cara de arriba.")]
    public Vector3 offsetCorte = Vector3.zero;
    [Tooltip("Rotación del plano en grados (X,Y,Z). 90,0,0 lo acuesta 'boca arriba'. Ajusta en Play Mode si no queda plano sobre la caja.")]
    public Vector3 rotacionCorte = new Vector3(90f, 0f, 0f);

    private float torrePosZInicial;
    private Vector3 soportePosInicial;

    void Start()
    {
        // Reseteo explícito. Este campo es público (se ve y se puede
        // quedar marcado en el Inspector fuera de Play Mode) y nunca se
        // reseteaba al arrancar — si quedó en true de una prueba anterior,
        // bloqueaba el efecto de corte desde el inicio sin avisar nada.
        yaSeMarco = false;

        if (scriptBandaMaster == null)
        {
            scriptBandaMaster = FindObjectOfType<Banda_Transportadora>();
        }

        if (torre != null)
        {
            torrePosZInicial = torre.position.z;
        }

        if (soporteHusillo != null)
        {
            soportePosInicial = soporteHusillo.position;
        }
    }

    void Update()
    {
        if (scriptBandaMaster == null || torre == null || soporteHusillo == null || husillo == null) return;

        // --- SI TODO ESTÁ EN FALSE EN EL PLC, MANTENER POSICIONES DE CASA ---
        if (!scriptBandaMaster.motorTorre && !scriptBandaMaster.pistonSoporte && !scriptBandaMaster.motorHusillo)
        {
            // Retorno forzado a coordenadas de reposo
            torre.position = Vector3.MoveTowards(torre.position, new Vector3(torre.position.x, torre.position.y, torrePosZInicial), velocidadTorre * Time.deltaTime);
            soporteHusillo.position = Vector3.MoveTowards(soporteHusillo.position, soportePosInicial, velocidadVertical * Time.deltaTime);
            return;
        }

        // --- 1. CONTROL DE LA TORRE (sin cambios) ---
        float zObjetivo = scriptBandaMaster.motorTorre ? (torrePosZInicial + avanceTorreMax) : torrePosZInicial;
        float nuevaZ = Mathf.MoveTowards(torre.position.z, zObjetivo, velocidadTorre * Time.deltaTime);
        torre.position = new Vector3(torre.position.x, torre.position.y, nuevaZ);

        scriptBandaMaster.sensorTorreLlegada = (Mathf.Abs(torre.position.z - (torrePosZInicial + avanceTorreMax)) < 0.05f);

        // --- 2. CONTROL DEL SOPORTE (sin cambios) ---
        if (scriptBandaMaster.pistonSoporte)
        {
            Vector3 pos = soporteHusillo.position;
            pos.y -= velocidadVertical * Time.deltaTime;
            pos.y = Mathf.Clamp(pos.y, limiteYMinSoporte, limiteYMaxSoporte);
            soporteHusillo.position = pos;
        }
        else
        {
            Vector3 pos = soporteHusillo.position;
            pos.y += velocidadVertical * Time.deltaTime;
            pos.y = Mathf.Clamp(pos.y, limiteYMinSoporte, limiteYMaxSoporte);
            soporteHusillo.position = pos;
        }

        scriptBandaMaster.sensorSoporteAbajo = (Mathf.Abs(soporteHusillo.position.y - limiteYMinSoporte) < 0.05f);
        scriptBandaMaster.sensorSoporteArriba = (Mathf.Abs(soporteHusillo.position.y - limiteYMaxSoporte) < 0.05f);

        // --- 3. GIRO DEL HUSILLO (sin cambios) ---
        if (scriptBandaMaster.motorHusillo)
        {
            husillo.Rotate(0, velocidadHusillo * Time.deltaTime, 0, Space.Self);
        }

        // --- 4. EFECTO DE CORTE ---
        if (scriptBandaMaster.bandera2 && !yaSeMarco)
        {
            // Diagnóstico — nos dice cuál de las condiciones es la
            // que está fallando, en vez de solo no hacer nada en silencio.
            if (caja == null)
            {
                Debug.LogWarning("Bandera2 está en TRUE pero el campo 'Caja' está vacío en el Inspector — arrastra ahí el GameObject de la caja.");
            }
            else
            {
                GenerarCorte();
                yaSeMarco = true;
            }
        }

        if (!scriptBandaMaster.sensorPieza)
        {
            yaSeMarco = false;
        }
    }

    void GenerarCorte()
    {
        // Diagnóstico — antes esto salía en silencio si algo era
        // null; ahora nos dice cuál.
        if (texturaCorte == null) { Debug.LogWarning("GenerarCorte: 'Textura Corte' está vacío en el Inspector."); return; }
        if (herramienta == null) { Debug.LogWarning("GenerarCorte: 'Herramienta' está vacío en el Inspector."); return; }
        if (caja == null) { Debug.LogWarning("GenerarCorte: 'Caja' es null (no debería pasar aquí, ya se validó antes)."); return; }

        Debug.Log("GenerarCorte: creando el plano en " + (caja.position + offsetCorte));

        // Se armo un Quad (plano simple) en tiempo de ejecución en
        // vez de instanciar un Prefab, y le pegamos la textura encima.
        GameObject corte = GameObject.CreatePrimitive(PrimitiveType.Quad);

        // minúsculas a propósito: ResetCajaPorTiempo.cs busca "corte" en el
        // nombre (Contains es sensible a mayúsculas) para saber qué destruir.
        corte.name = "corte_marca";

        // Un Quad trae un collider de caja por defecto; lo desactiva
        // (no lo se destruye) para que el efecto sea instantáneo. Destroy()
        // se aplica hasta el final del frame, y en esa ventana el collider
        // sólido nuevo, aparecido justo encima de la caja, empujaba todo
        // con la física — eso era lo que trababa el ciclo.
        Collider colisionadorQuad = corte.GetComponent<Collider>();
        if (colisionadorQuad != null)
        {
            colisionadorQuad.enabled = false;
        }

        Renderer rend = corte.GetComponent<Renderer>();
        Shader shader = Shader.Find("Unlit/Texture");
        if (shader != null)
        {
            rend.material = new Material(shader);
            rend.material.mainTexture = texturaCorte;
        }
        else
        {
            Debug.LogError("No se encontró el shader 'Unlit/Texture'. Si usas URP, cambia el nombre del shader en GenerarCorte().");
        }

      
        corte.transform.position = caja.position + offsetCorte;
        corte.transform.rotation = Quaternion.Euler(rotacionCorte);
        corte.transform.localScale = new Vector3(tamanoCorte.x, tamanoCorte.y, 1f);

        corte.transform.SetParent(caja, true);
    }
}