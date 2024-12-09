namespace PrintCostCalculator3d
{
    public static class PrinterViewManager
    {
        public static string TranslateGroup(Printer3dType group)
        {
            return group switch
            {
                Printer3dType.FDM => Resources.Localization.Strings.FDM,
                Printer3dType.SLA => Resources.Localization.Strings.SLA,
                Printer3dType.CDLP => Resources.Localization.Strings.CDLP,
                Printer3dType.DLP => Resources.Localization.Strings.DLP,
                Printer3dType.MJ => Resources.Localization.Strings.MJ,
                Printer3dType.NPJ => Resources.Localization.Strings.NPJ,
                Printer3dType.DOD => Resources.Localization.Strings.DOD,
                Printer3dType.BJ => Resources.Localization.Strings.BJ,
                Printer3dType.MJF => Resources.Localization.Strings.MJF,
                Printer3dType.SLS => Resources.Localization.Strings.SLS,
                Printer3dType.SLM => Resources.Localization.Strings.SLM,
                Printer3dType.DMLS => Resources.Localization.Strings.DMLS,
                Printer3dType.EBM => Resources.Localization.Strings.EBM,
                Printer3dType.LENS => Resources.Localization.Strings.LENS,
                Printer3dType.EBAM => Resources.Localization.Strings.EBAM,
                _ => Resources.Localization.Strings.SettingsGroupNotFound,
            };
        }
    }
}
