using UnityEngine;
public class Sensor_Zona : MonoBehaviour
{
    [Header("Referencia a la Banda Transportadora")]
    public Banda_Transportadora scriptBanda;
    private void Start()
    {
        // Buscar el script principal de la banda si no se asignó en el Inspector
        if (scriptBanda == null)
        {
            scriptBanda = FindObjectOfType<Banda_Transportadora>();
        }
    }
    private void OnTriggerEnter(Collider other)
    {
        // Al entrar la caja, activa el sensor para el PLC
        if (other.CompareTag("Pieza") || other.name.Contains("carton"))
        {
            if (scriptBanda != null)
            {
                // CAMBIO: antes era "scriptBanda.sensorPieza = true;" — solo
                // tocaba la variable local y nunca le avisaba al PLC. Este método sí escribe al PLC al instante
                scriptBanda.NotificarSensorPieza(true);
                Debug.Log("¡Caja en Zona de Detección! Flag enviada a TIA Portal.");
            }
        }
    }
    private void OnTriggerExit(Collider other)
    {
        // Al salir o ser removida la caja, apaga el sensor
        if (other.CompareTag("Pieza") || other.name.Contains("carton"))
        {
            if (scriptBanda != null)
            {
                scriptBanda.NotificarSensorPieza(false);
                Debug.Log("Caja fuera de la Zona. Flag apagada.");
            }
        }
    }
}