using System;

namespace PrintCostCalculator3d.Utilities
{
    public class EventSystemRedirectSettingsArgs : EventArgs
    {
        public SettingsViewName Setting { get; set; }
        public string Args { get; set; } = string.Empty;

        public EventSystemRedirectSettingsArgs(SettingsViewName name)
        {
            Setting = name;
            //Args = args;
        }
    }
}
