using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using Gyroscope = UnityEngine.InputSystem.Gyroscope;

/// <summary>
/// Envia os pacotes de estado do controlador por UDP para o PC.
/// </summary>

public class ControllerSender : MonoBehaviour
{
    [SerializeField] private int port = 5055;

    private UdpClient udpClient;
    private IPEndPoint target;
    private int sequence;
    private long sentCount;
    private long failedCount;

    public int Port => port;
    public bool HasTarget => target != null;
    public long SentCount => sentCount;

    private void Awake()
    {
        udpClient = new UdpClient();
    }

    /// <summary>
    /// Define o destino para onde os pacotes serão enviados.
    /// </summary>
    public bool Connect(string ipAddress)
    {
        if (string.IsNullOrWhiteSpace(ipAddress))
            return false;

        IPAddress ip;
        if (!IPAddress.TryParse(ipAddress.Trim(), out ip))
            return false;

        target = new IPEndPoint(ip, port);
        return true;
    }

    public void Disconnect()
    {
        target = null;
    }

    public void Send(Vector2 position)
    {
        if (target == null || udpClient == null)
            return;

        ControllerPacket packet = new ControllerPacket
        {
            v = 1,
            seq = sequence++,
            x = position.x,
            y = position.y
        };

        string json = JsonUtility.ToJson(packet);
        byte[] bytes = Encoding.UTF8.GetBytes(json);

        try
        {
            udpClient.Send(bytes, bytes.Length, target);
            sentCount++;
        }
        catch (SocketException e)
        {
            failedCount++;
            if (failedCount == 1 || failedCount % 120 == 0)
                Debug.LogWarning($"[ControllerSender] Falha ao enviar: {e.Message}");
        }
    }

    private void OnDestroy()
    {
        if (udpClient != null)
            udpClient.Close();
    }
}
