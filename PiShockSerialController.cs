using System;
using System.IO.Ports;
using System.Threading;
using CUShock;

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
        if (pN.Equals("auto"))
        {
            Plugin.Logger.LogInfo("Autodetecting port");
            bool verified = false;
            foreach (string port in SerialPort.GetPortNames())
            {
                try
                {
                    serialPort = new SerialPort(port, PSBaudRate, PSParity, PSDataBits, PSStopBits);
                    serialPort.Open();
                    serialPort.ReadTimeout = 100;
                }
                catch (Exception e)
                {
                    Plugin.Logger.LogWarning($"Could not connect to port {port}: {e}");
                    continue;
                }

                Thread verifyThread = new Thread(() =>
                {
                    int attempts = 100;
                    while (attempts-- > 0)
                    {
                        try
                        {
                            string line = serialPort.ReadLine();
                            //Plugin.Logger.LogInfo($"raw: {line}");
                            if (line.Contains("{\"cmd\": \"info\"}"))
                            {
                                verified = true;
                                break;
                            }
                        }
                        catch (TimeoutException) { }
                        catch (Exception)
                        {
                            break;
                        }
                    }
                });
                verifyThread.Start();
                CommandInfo();
                verifyThread.Join();

                if (verified)
                {
                    portName = port;
                    break;
                }
                else
                {
                    Plugin.Logger.LogWarning($"Could not verify port {port}");
                }
                
            }
            if (!verified)
            {
                if (SerialPort.GetPortNames().Length > 0)
                {
                    Plugin.Logger.LogError($"Could not detected PiShock hub");
                }
                else
                {
                    Plugin.Logger.LogError($"Serial API unavailable: Could not detect any USB devices. Check USB connection to hub.");
                }
            }
        }
        else
        {
            portName = pN;
            try
            {
                serialPort = new SerialPort(portName, PSBaudRate, PSParity, PSDataBits, PSStopBits);
                serialPort.Open();
            }
            catch (Exception e)
            {
                Plugin.Logger.LogError($"Serial API unavailable: Could not connect to port {portName}. Check USB connection to hub and/or port name: {e}");
                return;
            }
        }
        
        readThread = new Thread(() =>
        {
            bool cont = true;
            while (cont)
            {
                try
                {
                    string line = serialPort.ReadLine();
                    //Plugin.Logger.LogInfo($"{line.Length}L: {line}");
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
        CommandInfo();
        Plugin.Logger.LogInfo($"Connected to serial device on port {portName}");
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