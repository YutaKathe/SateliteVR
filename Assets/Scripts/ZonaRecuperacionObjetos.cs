using System.Collections.Generic;
using UnityEngine;

public class ZonaRecuperacionObjetos : MonoBehaviour
{
    public enum Modo
    {
        VolverAlEntrar,   // Zona de "suelo": el objeto toca la zona y regresa
        VolverAlSalir     // Zona que cubre la habitación: el objeto sale y regresa
    }

    [Header("Configuración")]
    [SerializeField] private Modo modo = Modo.VolverAlEntrar;
    [SerializeField] private string etiquetaInteractuable = "Interactable";

    private struct PosicionInicial
    {
        public Vector3 posicion;
        public Quaternion rotacion;
    }

    private readonly Dictionary<Rigidbody, PosicionInicial> posiciones = new();

    private void Start()
    {
        GameObject[] objetos = GameObject.FindGameObjectsWithTag(etiquetaInteractuable);

        foreach (GameObject obj in objetos)
        {
            if (obj.TryGetComponent(out Rigidbody rb))
            {
                posiciones[rb] = new PosicionInicial
                {
                    posicion = obj.transform.position,
                    rotacion = obj.transform.rotation
                };
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (modo == Modo.VolverAlEntrar)
            Recuperar(other);
    }

    private void OnTriggerExit(Collider other)
    {
        if (modo == Modo.VolverAlSalir)
            Recuperar(other);
    }

    private void Recuperar(Collider other)
    {
        Rigidbody rb = other.attachedRigidbody;

        if (rb == null || !posiciones.TryGetValue(rb, out PosicionInicial inicial))
            return;

        // Quitar la velocidad para que no salga disparado de nuevo
        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        rb.transform.SetPositionAndRotation(inicial.posicion, inicial.rotacion);
    }
}