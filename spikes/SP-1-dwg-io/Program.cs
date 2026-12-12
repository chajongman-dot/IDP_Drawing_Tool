System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
string cmd = args.Length > 0 ? args[0] : "all";
switch (cmd)
{
    case "step0": Step0.Run(); break;
    case "step1": Step1.Run(); break;
    case "step2": Step2.Run(); Step2b.Run(); break;
    case "step3": Step3.Run(); break;
    case "sp2": Sp2.Run(); break;
    case "step5": Step5.Run(); break;
    case "step5b": Step5b.Run(); break;
    case "handle-rate": HandleRate.Run(args[1], args[2]); break;
    case "human": Human.Run(); break;
    case "step2b": Step2b.Run(); break;
    case "all": Step0.Run(); Step1.Run(); Step2.Run(); Step2b.Run(); Step3.Run(); Step5.Run(); Step5b.Run(); Sp2.Run(); Human.Run(); break;
    default: Console.WriteLine("usage: all | step0|step1|step2|step2b|step3|step5|step5b|sp2|human | handle-rate <A.dwg> <B.dwg>"); break;
}
