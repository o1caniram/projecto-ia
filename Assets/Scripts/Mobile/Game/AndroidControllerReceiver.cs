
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
    private bool serveRequestPending;
    private bool hasSequence;
    private int lastSequence;
    private bool hasServeRequestId;
    private int lastServeRequestId;
    private IPEndPoint senderEndPoint;
    private string senderSession;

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

    public bool ConsumeServeRequest()
    {
        bool requestPending = serveRequestPending;
        serveRequestPending = false;
        return requestPending;
    }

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

                if (packet == null ||
                    packet.v != ControllerPacket.CurrentVersion)
                    continue;

                bool connectionTimedOut =
                    !hasReceivedAnyPacket ||
                    SecondsSinceLastPacket > connectionTimeout;
                bool endpointChanged =
                    senderEndPoint != null &&
                    !senderEndPoint.Equals(remoteEndPoint);
                bool sessionChanged =
                    hasReceivedAnyPacket &&
                    !string.Equals(
                        senderSession,
                        packet.senderSession,
                        StringComparison.Ordinal);

                if (!connectionTimedOut && (endpointChanged || sessionChanged))
                    continue;

                if (connectionTimedOut)
                {
                    hasSequence = false;
                    if (endpointChanged || sessionChanged || senderEndPoint == null)
                    {
                        hasServeRequestId = false;
                        lastServeRequestId = 0;
                    }
                }

                if (hasSequence && !IsNewerSequence(packet.seq, lastSequence))
                    continue;

                if (packet.serve &&
                    packet.serveRequestId != 0 &&
                    (!hasServeRequestId ||
                     IsNewerSequence(packet.serveRequestId, lastServeRequestId)))
                {
                    serveRequestPending = true;
                    lastServeRequestId = packet.serveRequestId;
                    hasServeRequestId = true;
                }

                latest = packet;
                senderEndPoint = remoteEndPoint;
                senderSession = packet.senderSession;
                lastSequence = packet.seq;
                hasSequence = true;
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

    private static bool IsNewerSequence(int candidate, int previous)
    {
        return unchecked(candidate - previous) > 0;
    }

    private void OnDestroy()
    {
        udpClient?.Close();
        udpClient = null;
    }
}
