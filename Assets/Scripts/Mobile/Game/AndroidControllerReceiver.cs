using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

/// <summary>
/// Classe responsável por escutar os pacotes UDP enviados pela aplicação Android
/// e disponibiliza o último estado para o resto do jogo.
/// </summary>
public class AndroidControllerReceiver : MonoBehaviour
{
    [Header("Rede")]
    [SerializeField] private int port = 5055;

    [Header("Diagnóstico")]
    [Tooltip("Tempo sem pacotes (em segundos) a partir do qual o controlador é considerado desligado.")]
    [SerializeField] private float disconnectTimeout = 0.5f;

    // Rede ou Thread
    private UdpClient udpClient;
    private Thread receiveThread;
    private volatile bool isRunning;

    // Partilhado entre a receiveThread e a mainThread
    private readonly object gate = new object();
    private string latestJson = "";
    private int receivedDatagrams;

    // Usado apenas na mainThread
    private ControllerPacket latestPacket = new ControllerPacket();
    private int lastProcessedCount;
    private long packetCount;
    private float lastReceivedTime = -1f;

    public int Port => port;
    public long PacketCount => packetCount;
    public bool HasReceivedAnyPacket => packetCount > 0;
    public ControllerPacket Latest => latestPacket;

    public float SecondsSinceLastPacket
    {
        get
        {
            if (!HasReceivedAnyPacket)
                return float.PositiveInfinity;

            return Mathf.Max(0f, Time.time - lastReceivedTime);
        }
    }

    public bool IsConnected => HasReceivedAnyPacket && SecondsSinceLastPacket <= disconnectTimeout;

    private void Awake()
    {
        try
        {
            udpClient = new UdpClient(new IPEndPoint(IPAddress.Any, port));
            udpClient.Client.ReceiveTimeout = 250;
        }
        catch (Exception e)
        {
            Debug.LogError($"[AndroidControllerReceiver] Não foi possível abrir a porta UDP {port}:{e.Message}");
            udpClient = null;
            return;
        }

        isRunning = true;
        receiveThread = new Thread(ReceiveLoop);
        receiveThread.IsBackground = true;
        receiveThread.Start();

        Debug.Log($"[AndroidControllerReceiver] A escutar UDP na porta {port}.");
    }

    private void Update()
    {
        int currentCount;
        string json;

        lock (gate)
        {
            currentCount = receivedDatagrams;
            json = latestJson;
        }

        if (currentCount == lastProcessedCount)
            return;

        lastProcessedCount = currentCount;

        ControllerPacket packet = JsonUtility.FromJson<ControllerPacket>(json);

        if (packet == null || packet.v != 1)
            return;

        latestPacket = packet;
        packetCount++;
        lastReceivedTime = Time.time;
    }

    private void OnDestroy()
    {
        StopReceiver();
    }

    private void OnApplicationQuit()
    {
        StopReceiver();
    }

    private void StopReceiver()
    {
        isRunning = false;

        if (udpClient != null)
        {
            udpClient.Close();
            udpClient = null;
        }

        if (receiveThread != null)
        {
            if (receiveThread.IsAlive)
                receiveThread.Join(500);
            receiveThread = null;
        }
    }

    /// <summary>
    /// Corre numa thread de fundo: só recebe bytes e guarda o último texto.
    /// </summary>
    private void ReceiveLoop()
    {
        UdpClient client = udpClient;
        if (client == null)
            return;
        IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);

        while (isRunning)
        {
            try
            {
                byte[] data = client.Receive(ref remote);

                lock (gate)
                {
                    latestJson = Encoding.UTF8.GetString(data);
                    receivedDatagrams++;
                }
            }
            catch (SocketException e)
            {
                if (e.SocketErrorCode == SocketError.TimedOut ||
                    e.SocketErrorCode == SocketError.WouldBlock)
                {
                    continue; // timeout normal: voltar a tentar
                }

                if (isRunning)
                    Debug.LogWarning($"[AndroidControllerReceiver] Erro de socket: {e.SocketErrorCode}");

                break;
            }
            catch (ObjectDisposedException)
            {
                break; // socket fechado durante a paragem
            }
            catch (Exception e)
            {
                if (isRunning)
                    Debug.LogWarning($"[AndroidControllerReceiver] Erro a receber: {e.Message}");
            }
        }
    }
}
