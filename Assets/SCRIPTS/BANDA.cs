using UnityEngine;
using System;
using S7.Net;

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

    [Header("Base de Datos Local (Sincronizada con el PLC)")]
    // Lecturas del PLC
    [HideInInspector] public bool motorTorre;
    [HideInInspector] public bool pistonSoporte;
    [HideInInspector] public bool motorHusillo;
    [HideInInspector] public bool resetCaja;
    // Escrituras hacia el PLC
    public bool sensorPieza = false;
    [HideInInspector] public bool sensorTorreLlegada;
    [HideInInspector] public bool sensorSoporteAbajo;
    [HideInInspector] public bool sensorSoporteArriba;

    private Material banda_material;

    void Start()
    {
        banda_material = GetComponent<Renderer>().material;
        plc = new Plc(CpuType.S71200, ipPLC, 0, 1);
        try
        {
            plc.Open();
            if (plc.IsConnected) Debug.Log("¡Línea de producción conectada al PLC!");
        }
        catch (Exception e) { Debug.LogError("Error de Red: " + e.Message); }
    }

    void Update()
    {
        if (plc != null && plc.IsConnected)
        {
            try
            {
                // 1. LECTURAS DIRECTAS Y SEGURAS DESDE EL PLC
                // S7.Net en versiones modernas permite leer el tipo exacto usando un casting directo
                // pero para asegurar que no choque con la memoria, usamos object y lo convertimos limpiamente.

                object bEncendida = plc.Read("DB1.DBX0.0");
                if (bEncendida != null) banda_encendida = (bool)bEncendida;

                object mTorre = plc.Read("DB1.DBX0.1");
                if (mTorre != null) motorTorre = (bool)mTorre;

                object pSoporte = plc.Read("DB1.DBX0.2");
                if (pSoporte != null) pistonSoporte = (bool)pSoporte;

                object mHusillo = plc.Read("DB1.DBX0.3");
                if (mHusillo != null) motorHusillo = (bool)mHusillo;

                object rCaja = plc.Read("DB1.DBX1.0");
                if (rCaja != null) resetCaja = (bool)rCaja;

                // 2. ESCRIBIR TODOS LOS SENSORES AL PLC (Esto se mantiene igual)
                plc.Write("DB1.DBX0.4", sensorPieza);
                plc.Write("DB1.DBX0.5", sensorTorreLlegada);
                plc.Write("DB1.DBX0.6", sensorSoporteAbajo);
                plc.Write("DB1.DBX0.7", sensorSoporteArriba);
            }
            catch (Exception ex) { Debug.LogWarning("Fallo en refresco de datos: " + ex.Message); }
        }

        if (banda_encendida)
        {
            float offset = Time.time * velocidad * 0.1f;
            banda_material.mainTextureOffset = new Vector2(offset, 0);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Pieza")) { sensorPieza = true; }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Pieza")) { sensorPieza = false; }
    }

    void OnCollisionStay(Collision collision)
    {
        Rigidbody rb = collision.rigidbody;
        if (rb == null) return;
        rb.WakeUp();
        Vector3 direccion = new Vector3(-moverX, 0, moverZ).normalized;

        if (banda_encendida)
        {
            Vector3 velocidadObjective = direccion * velocidad;
            velocidadObjective.y = rb.velocity.y;
            rb.velocity = Vector3.Lerp(rb.velocity, velocidadObjective, Time.deltaTime * 10f);
        }
        else
        {
            Vector3 v = rb.velocity;
            v.x = Mathf.Lerp(v.x, 0, Time.deltaTime * 5f);
            v.z = Mathf.Lerp(v.z, 0, Time.deltaTime * 5f);
            rb.velocity = v;
        }
    }
}