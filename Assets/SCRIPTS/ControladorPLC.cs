using UnityEngine;
using System;
using S7.Net; // <--- Esto activa la librería de Siemens que metimos a Plugins

public class ControladorPLC : MonoBehaviour 
{
    private Plc plc;

    [Header("Configuracion de Red")]
    public string ipPLC = "127.0.0.1"; // IP del puente de simulación

    [Header("Variables leidas del PLC")]
    public bool animacionActiva;  // Aquí se guardará el Bit del PLC
    public float velocidadMotor;  // Aquí se guardará el Real (Float) del PLC

    // [Header("Tus Animaciones")]
    // public Animator miAnimador; // <-- Descomenta esto después para arrastrar tu objeto animado

    void Start() 
    {
        // Inicializamos la conexión indicando: Tipo de PLC (S7-1200), IP, Rack 0 y Slot 1
        plc = new Plc(CpuType.S71200, ipPLC, 0, 1);

        try 
        {
            plc.Open(); // Abre el puerto de red
            if (plc.IsConnected) {
                Debug.Log("¡Conexión exitosa con el PLC!");
            }
        }
        catch (Exception e) {
            Debug.LogError("Error de conexión: " + e.Message);
        }
    }

    void Update() 
    {
        // Si la comunicación está activa, leemos en cada fotograma del juego
        if (plc != null && plc.IsConnected) 
        {
            try 
            {
                // 1. LEER BIT: Bloque DB1, Bit en la posición 0.0 (DB1.DBX0.0)
                animacionActiva = (bool)plc.Read("DB1.DBX0.0");

                // 2. LEER REAL (FLOAT): Bloque DB1, Doble palabra en la posición 2 (DB1.DBD2)
                var datoVelocidad = plc.Read("DB1.DBD2");
                if (datoVelocidad != null)
                {
                    // 1. Convertimos el dato a un número entero de 32 bits (DWord)
                    uint valorDword = (uint)datoVelocidad;

                    // 2. Lo pasamos a un arreglo de bytes invertido (Siemens maneja Big-Endian)
                    byte[] bytes = BitConverter.GetBytes(valorDword);
                    Array.Reverse(bytes);

                    // 3. Convertimos esos bytes a un número Float nativo de Unity
                    velocidadMotor = BitConverter.ToSingle(bytes, 0);
                }
                // ============================================================
                // AQUÍ ES DONDE CONECTAS TU ANIMACIÓN ACTUAL DE UNITY:
                // ============================================================
                // Si la variable del PLC está activa, le mandas el parámetro a tu Animator, por ejemplo:
                // if (animacionActiva == true) {
                //     miAnimador.SetBool("estaMoviendose", true);
                // } else {
                //     miAnimador.SetBool("estaMoviendose", false);
                // }
            }
            catch (Exception ex) {
                Debug.LogWarning("Error al leer datos: " + ex.Message);
            }
        }
    }

    // Al cerrar el juego en Unity, colgamos el teléfono para liberar el puerto del PLC
    void OnApplicationQuit() 
    {
        if (plc != null && plc.IsConnected) {
            plc.Close();
            Debug.Log("Conexión con el PLC cerrada.");
        }
    }
}
