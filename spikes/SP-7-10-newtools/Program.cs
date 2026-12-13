System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
string cmd = args.Length > 0 ? args[0] : "all";
switch (cmd)
{
    case "probe": Probe.Run(); break;
    case "sp8": Sp8.Run(); break;
    case "sp9": Sp9.Run(); break;
    case "sp7": Sp7.Run(); break;
    case "sp10": Sp10.Run(); break;
    case "human": HumanH4.Run(); break;
    case "all": Sp8.Run(); Sp9.Run(); Sp7.Run(); Sp10.Run(); HumanH4.Run(); break;
    default: Console.WriteLine("usage: all|sp8|sp9|sp7|sp10|human|probe"); break;
}
