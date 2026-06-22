using UnityEngine;

public class ResetCajaPorTiempo : MonoBehaviour
{
    [Header("Referencias")]
    public Transform puntoInicio;
    public ProcesoTorre procesoTorre;
    public Banda_Transportadora scriptBandaMaster; // Referencia para escuchar al PLC

    void Update()
    {
        // El PLC manda la señal de Reset a través del script máster: DB1.DBX1.0
        if (scriptBandaMaster != null && scriptBandaMaster.resetCaja)
        {
            ReiniciarCaja();
        }
    }

    void ReiniciarCaja()
    {
        // 1. Regresar la caja al punto de inicio físico
        transform.position = puntoInicio.position;

        // 2. Eliminar de golpe todos los cortes que se clonaron como hijos
        foreach (Transform hijo in transform)
        {
            if (hijo.CompareTag("Corte") || hijo.name.Contains("prefabCorte") || hijo.name.Contains("corte"))
            {
                Destroy(hijo.gameObject);
            }
        }

        // 3. Resetear la bandera para que permita maquinar la nueva caja limpia
        if (procesoTorre != null)
        {
            procesoTorre.yaSeMarco = false;
        }

        Debug.Log("Caja reiniciada a la posición inicial por orden del PLC.");
    }
}