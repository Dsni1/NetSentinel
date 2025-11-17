using SharpPcap;
using PacketDotNet;
using System.Collections.ObjectModel;
using System.Windows;

namespace NetSentinel
{
    public class PacketInfo
    {
        public string Timestamp { get; set; }
        public string SourceIP { get; set; }
        public string DestinationIP { get; set; }
        public string Protocol { get; set; }
        public int Length { get; set; }
    }

    public partial class MainWindow : Window
    {
        private CaptureDeviceList devices;
        private ICaptureDevice selectedDevice;

        public ObservableCollection<PacketInfo> PacketList { get; set; }
            = new ObservableCollection<PacketInfo>();

        public MainWindow()
        {
            InitializeComponent();
            LoadInterfaces();
            PacketGrid.ItemsSource = PacketList;
        }

        private void LoadInterfaces()
        {
            devices = CaptureDeviceList.Instance;

            foreach (var dev in devices)
                InterfaceList.Items.Add(dev.Description);

            if (devices.Count > 0)
                InterfaceList.SelectedIndex = 0;
        }

        private void StartButtonClick(object sender, RoutedEventArgs e)
        {
            if (InterfaceList.SelectedIndex < 0) return;

            selectedDevice = devices[InterfaceList.SelectedIndex];

            selectedDevice.OnPacketArrival += SelectedDeviceOnPacketArrival;
            selectedDevice.Open(DeviceModes.Promiscuous, 1000);

            selectedDevice.StartCapture();

            StartButton.IsEnabled = false;
            StopButton.IsEnabled = true;

            PacketList.Clear(); 
        }

        private void StopButtonClick(object sender, RoutedEventArgs e)
        {
            if (selectedDevice == null) return;

            selectedDevice.StopCapture();
            selectedDevice.Close();

            StartButton.IsEnabled = true;
            StopButton.IsEnabled = false;
        }

        private void SelectedDeviceOnPacketArrival(object sender, PacketCapture e)
        {
            try
            {
                var raw = e.GetPacket();
                var packet = Packet.ParsePacket(raw.LinkLayerType, raw.Data);

                var ip = packet.Extract<IPPacket>();
                if (ip == null) return;

                var info = new PacketInfo
                {
                    Timestamp = raw.Timeval.Date.ToLongTimeString(),
                    SourceIP = ip.SourceAddress.ToString(),
                    DestinationIP = ip.DestinationAddress.ToString(),
                    Protocol = ip.Protocol.ToString(),
                    Length = ip.TotalLength
                };

                Dispatcher.Invoke(() =>
                {
                    PacketList.Add(info);

                    if (PacketList.Count > 5000)
                        PacketList.RemoveAt(0);
                });
            }
            catch { }
        }
    }


}
