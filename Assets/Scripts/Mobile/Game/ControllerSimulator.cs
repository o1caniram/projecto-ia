using UnityEngine;
using System.Net.Sockets;
using System.Text;

/// <summary>
/// Simulador temporário do Controlador Android.
/// Envia pacotes de teste para o receptor local, sem telemóvel.
/// Desmarcar o "Send Enabled" no Inspector para desligar o envio de pacotes.
/// </summary>

public class ControllerSimulator : MonoBehaviour
{
    [Header("Destino")]
    [SerializeField] private string targetIp = "127.0.0.1";
    [SerializeField] private int targetPort = 5055;

    [Header("Simulação")]
    [SerializeField] private bool sendEnabled = true;
    [SerializeField] private float sendRate = 60f;
    [SerializeField] private float amplitudeX = 0.2f;
    [SerializeField] private float amplitudeY = 0.2f;

    private UdpClient sender;
    private float accumulator;
    private int sequence;

    private void Update()
    {
        if (!sendEnabled || sender == null)
        {
            accumulator = 0f;
            return;
        }

        accumulator += Time.unscaledDeltaTime;

        float step = 1f / Mathf.Max(1f, sendRate);
        while (accumulator >= step)
        {
            accumulator -= step;
            SendOne();
        }
    }

    private void SendOne()
    {
        ControllerPacket packet = new ControllerPacket
        {
            v = ControllerPacket.CurrentVersion,
            seq = sequence++,
            x = Mathf.Sin(Time.time * 2f) * amplitudeX,
            y = Mathf.Cos(Time.time * 2f) * amplitudeY,
            z = -0.7f
        };

        string json = JsonUtility.ToJson(packet);
        byte[] bytes = Encoding.UTF8.GetBytes(json);

        try
        {
            sender.Send(bytes, bytes.Length, targetIp, targetPort);
        }
        catch (SocketException e)
        {
            Debug.LogWarning($"[ControllerSimulator] Falha ao enviar: {e.Message}");
        }
    }

    private void Awake()
    {
        sender = new UdpClient();
    }

    private void OnDestroy()
    {
        if (sender != null)
            sender.Close();
    }
}
