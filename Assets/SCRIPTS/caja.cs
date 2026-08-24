using UnityEngine;
public class ResetCajaPorTiempo : MonoBehaviour
{
    [Header("Referencias")]
    public Transform puntoInicio;
    public ProcesoTorre procesoTorre;
    public Banda_Transportadora scriptBandaMaster; // Referencia para escuchar al PLC
    private Rigidbody rb;
    private bool yaSeReinicioEnEstePulso = false;
    void Start()
    {
        // Guardamos la referencia del Rigidbody de la caja desde el inicio
        rb = GetComponent<Rigidbody>();
    }
    void Update()
    {
        if (scriptBandaMaster == null) return;
        // El PLC manda la señal de Reset a través del script máster: DB1.DBX1.0
        if (scriptBandaMaster.resetCaja)
        {
            // Solo reinicia la primera vez que detecta el TRUE del PLC
            if (!yaSeReinicioEnEstePulso)
            {
                ReiniciarCaja();
                yaSeReinicioEnEstePulso = true;

                // Tenemos que avisarle al PLC que ya lo procesamos, o se quedaría en
                // TRUE para siempre y la siguiente caja nunca se
                // reiniciaría. Sin esto, el arreglo del lado del PLC rompe
                // el reinicio de la segunda caja en adelante.
                scriptBandaMaster.ConfirmarResetCaja();
            }
        }
        else
        {
            // En cuanto el PLC apaga la señal (vuelve a FALSE), liberamos la bandera para el siguiente ciclo
            yaSeReinicioEnEstePulso = false;
        }
    }
    void ReiniciarCaja()
    {
        // 1. Regresar la caja al punto de inicio físico
        if (puntoInicio != null)
        {
            transform.position = puntoInicio.position;

            // Physics.SyncTransforms() obliga al motor de físicas a
            // re-evaluar de inmediato los colliders que se tocan en la
            // nueva posición, en vez de esperar al siguiente FixedUpdate.
            // Sin esto, el teletransporte por Transform puede dejar al
            // motor de físicas "desactualizado" un instante — y ese
            // instante puede ser justo cuando otra parte del código
            // consulta si hay overlap con el sensor.
            Physics.SyncTransforms();
        }
        // 2. DETENER LAS FUERZAS FÍSICAS (Crucial para que no herede inercias)
        if (rb != null)
        {
            // Si el Rigidbody se quedó dormido de una repetición
            // anterior (velocidad cero por un rato), despertarlo asegura
            // que el motor de físicas vuelva a procesar sus triggers en la
            // posición nueva en vez de ignorarlos.
            rb.WakeUp();
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        // 3. Eliminar de golpe todos los cortes que se clonaron como hijos
        foreach (Transform hijo in transform)
        {
            if (hijo.CompareTag("Corte") || hijo.name.Contains("prefabCorte") || hijo.name.Contains("corte"))
            {
                Destroy(hijo.gameObject);
            }
        }
        // 4. Resetear la bandera para que permita maquinar la nueva caja limpia
        if (procesoTorre != null)
        {
            procesoTorre.yaSeMarco = false;
        }
        Debug.Log("Caja reiniciada a la posición inicial y físicas puestas a cero por orden del PLC.");
    }
}