
using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

public class AndroidControllerReceiver : MonoBehaviour
{
    [Header("UDP Settings")]
    [SerializeField] private int port = 5055;
    [SerializeField] private float connectionTimeout = 2f;

    private UdpClient udpClient;
    private float lastPacketTime;
    private bool hasReceivedAnyPacket;

    private ControllerPacket latest;

    public ControllerPacket Latest => latest;

    public int Port => port;

    public bool HasReceivedAnyPacket => hasReceivedAnyPacket;

    public float SecondsSinceLastPacket =>
        hasReceivedAnyPacket
            ? Time.realtimeSinceStartup - lastPacketTime
            : float.MaxValue;

    public bool IsConnected =>
        hasReceivedAnyPacket &&
        SecondsSinceLastPacket <= connectionTimeout;

    private void Start()
    {
        try
        {
            udpClient = new UdpClient(port);
            udpClient.Client.Blocking = false;

            Debug.Log($"[AndroidControllerReceiver] À escuta na porta {port}.");
        }
        catch (Exception e)
        {
            Debug.LogError(
                "[AndroidControllerReceiver] Erro UDP: " + e.Message
            );
        }
    }

    private void Update()
    {
        if (udpClient == null)
            return;

        try
        {
            while (udpClient.Available > 0)
            {
                IPEndPoint remoteEndPoint =
                    new IPEndPoint(IPAddress.Any, 0);

                byte[] data = udpClient.Receive(ref remoteEndPoint);

                string json = Encoding.UTF8.GetString(data);

                ControllerPacket packet =
                    JsonUtility.FromJson<ControllerPacket>(json);

                if (packet == null || packet.v != 1)
                    continue;

                latest = packet;
                lastPacketTime = Time.realtimeSinceStartup;
                hasReceivedAnyPacket = true;
            }
        }
        catch (SocketException e)
        {
            Debug.LogWarning(
                "[AndroidControllerReceiver] Erro de recepção: " + e.Message
            );
        }
        catch (Exception e)
        {
            Debug.LogError(
                "[AndroidControllerReceiver] Erro: " + e.Message
            );
        }
    }

    private void OnDestroy()
    {
        udpClient?.Close();
        udpClient = null;
    }
}
