using System;
using System.IO.Ports;
using System.Threading;
using CUShock;
using UnityEngine.UIElements;

public class PiShockSerialController
{
    public const int PSBaudRate = 115200;
    public const Parity PSParity = Parity.None;
    public const int PSDataBits = 8;
    public const StopBits PSStopBits = StopBits.One;

    protected SerialPort serialPort;
    protected string portName;
    protected Thread readThread;

    public PiShockSerialController(string pN)
    {
        portName = pN;
        serialPort = new SerialPort(portName, PSBaudRate, PSParity, PSDataBits, PSStopBits);
        serialPort.Open();
        readThread = new Thread(() =>
        {
            bool cont = true;
            while (cont)
            {
                try
                {
                    string line = serialPort.ReadLine();
                    //Plugin.Logger.LogInfo(line);
                }
                catch(TimeoutException) { }
                catch (Exception e)
                {
                    Plugin.Logger.LogInfo($"Error reading port {portName}: {e.Message}");
                    serialPort.Close();
                    cont = false;
                }
            }
        });
        readThread.Start();
        Plugin.Logger.LogInfo($"Connect to serial device on port {portName}");
    }

    public void CommandInfo()
    {
        string json = "{" +
            "\"cmd\": \"info\"" +
        "}";
        serialPort.WriteLine(json);
    }

    public void Trigger(int shockerId, string op, int intensity, int duration)
    {
        string json = "{" +
            "\"cmd\": \"operate\"," +
            "\"value\": {" +
                "\"id\": " + shockerId + "," +
                "\"op\": \"" + op + "\"," +
                "\"duration\": " + duration + "," +
                "\"intensity\": " + intensity +
            "}" +
        "}";
        //Plugin.Logger.LogInfo($"Sending: {json}");
        serialPort.WriteLine(json);
    }
}