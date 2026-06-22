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

    [Header("Límites de Carrera")]
    public float limiteZMin = 0f;
    public float limiteZMax = 5f;
    public float limiteYMinSoporte = 0.5f;
    public float limiteYMaxSoporte = 2f;

    [Header("Corte")]
    public GameObject prefabCorte;
    public Transform herramienta;
    public bool yaSeMarco = false;

    private float torrePosZInicial;
    private Transform piezaActual; // Detectará dinámicamente la caja en la banda

    void Start()
    {
        torrePosZInicial = torre.position.z;
    }

    void Update()
    {
        if (scriptBandaMaster == null) return;

        // 1. CONTROL DE LA TORRE (AVANCE / RETORNO)
        if (scriptBandaMaster.motorTorre)
        {
            float nuevaZ = Mathf.Clamp(torre.position.z + velocidadTorre * Time.deltaTime, limiteZMin, limiteZMax);
            torre.position = new Vector3(torre.position.x, torre.position.y, nuevaZ);
        }
        else
        {
            float nuevaZ = Mathf.MoveTowards(torre.position.z, torrePosZInicial, velocidadTorre * Time.deltaTime);
            torre.position = new Vector3(torre.position.x, torre.position.y, nuevaZ);
        }
        scriptBandaMaster.sensorTorreLlegada = (torre.position.z >= limiteZMax - 0.05f);

        // 2. CONTROL DEL PISTÓN SOPORTE (BAJAR / SUBIR)
        if (scriptBandaMaster.pistonSoporte)
        {
            Vector3 nuevaPos = soporteHusillo.position;
            nuevaPos.y -= velocidadVertical * Time.deltaTime;
            nuevaPos.y = Mathf.Clamp(nuevaPos.y, limiteYMinSoporte, limiteYMaxSoporte);
            soporteHusillo.position = nuevaPos;
        }
        else
        {
            Vector3 nuevaPos = soporteHusillo.position;
            nuevaPos.y += velocidadVertical * Time.deltaTime;
            nuevaPos.y = Mathf.Clamp(nuevaPos.y, limiteYMinSoporte, limiteYMaxSoporte);
            soporteHusillo.position = nuevaPos;
        }
        scriptBandaMaster.sensorSoporteAbajo = (soporteHusillo.position.y <= limiteYMinSoporte + 0.05f);
        scriptBandaMaster.sensorSoporteArriba = (soporteHusillo.position.y >= limiteYMaxSoporte - 0.05f);

        // 3. CONTROL DEL HUSILLO Y GENERACIÓN DE CORTE
        if (scriptBandaMaster.motorHusillo)
        {
            husillo.Rotate(0, velocidadHusillo * Time.deltaTime, 0, Space.Self);

            if (scriptBandaMaster.sensorSoporteAbajo && !yaSeMarco && piezaActual != null)
            {
                GenerarCorte();
                yaSeMarco = true;
            }
        }
    }

    // Detectar qué caja está parada en la zona de la banda para pegarle el corte
    void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Pieza")) piezaActual = other.transform;
    }

    void GenerarCorte()
    {
        GameObject corte = Instantiate(prefabCorte);
        Vector3 pos = herramienta.position;
        pos.y = piezaActual.position.y + 25.3f;
        pos.z = piezaActual.position.z - 0.5f;
        pos.x = piezaActual.position.x + 0.5f;
        corte.transform.position = pos;
        corte.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
        corte.transform.SetParent(piezaActual, true);
    }
}