using UnityEngine;

public class Spawner : MonoBehaviour
{
    public GameObject prefabCaja; // Arrastra tu prefab de caja aquí

    public void CrearCaja()
    {
        Instantiate(prefabCaja, transform.position, Quaternion.identity);
    }

    void Start()
    {
        CrearCaja(); // Crea la primera caja al iniciar
    }
}