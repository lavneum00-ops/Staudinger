using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using S7.Net;
public class PLC_Comunicacion : MonoBehaviour
{
    private Plc plc;
    void Start()
    {
        plc = new Plc(CpuType.S71200, "127.0.0.1", 0, 1);

        try 
        {
            plc.Open();
            Debug.Log(" Conectado al PLC.");
        }
        catch
        {
            Debug.LogError(" No se pudo conectar al PLC");
        }
    }

   }
