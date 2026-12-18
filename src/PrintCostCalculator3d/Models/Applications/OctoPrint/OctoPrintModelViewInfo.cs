using AndreasReitberger.API.OctoPrint.Models;
using MahApps.Metro.IconPacks;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d.Models.Applications
{
    public class OctoPrintFileLocationOld
    {
        #region Static
        public static List<OctoPrintFileLocationOld> GetList()
        {
            List<OctoPrintFileLocationOld> list = new()
            {
                new OctoPrintFileLocationOld(new PackIconMaterial() { Kind = PackIconMaterialKind.Harddisk }) { Location = "local" },
                new OctoPrintFileLocationOld(new PackIconMaterial() { Kind = PackIconMaterialKind.MicroSd }) { Location = "sdcard" }
            };

            return list;
        }

        #endregion

        #region Properties
        public Canvas Icon { get; set; } = new();
        public string Location { get; set; } = string.Empty;
        #endregion

        #region Constructor
        public OctoPrintFileLocationOld() { }
        public OctoPrintFileLocationOld(PackIconMaterial icon)
        {
            Icon = new Canvas();
            Icon.Children.Add(icon);
        }
        #endregion

        #region Overrides
        public override string ToString()
        {
            return Location;
        }
        #endregion
    }

    public class OctoPrintModelViewInfo
    {
        public string Name { get; set; } = string.Empty;
        public string TranslatedName { get; set; } = string.Empty;
        public Canvas Icon { get; set; } = new();
        public OctoPrintModelViewManager.Group Group { get; set; }
        public string GroupName { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string TranslatedGroup { get; set; } = string.Empty;
        public bool IsVisible { get; set; }
        public bool IsExpanded { get; set; }
        public bool Selected { get; set; }
        public OctoPrintModel? Model { get; set; }

        public OctoPrintModelViewInfo()
        {

        }

        public OctoPrintModelViewInfo(string name, Canvas icon, OctoPrintModelViewManager.Group group)
        {
            Name = TranslatedName = name;
            Icon = icon;
            Group = group;
            TranslatedGroup = OctoPrintModelViewManager.TranslateGroup(group);
        }
        public OctoPrintModelViewInfo(string name, Canvas icon, string group, string type)
        {
            Name = TranslatedName = name;
            Icon = icon;
            GroupName = group;
            Type = type;
        }

        public OctoPrintModelViewInfo(string name, UIElement uiElement, OctoPrintModelViewManager.Group group)
        {
            Name = TranslatedName = name;
            Canvas canvas = new();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            Group = group;
            TranslatedGroup = OctoPrintModelViewManager.TranslateGroup(group);
        }
        public OctoPrintModelViewInfo(string name, UIElement uiElement, string group, string type)
        {
            Name = TranslatedName = name;
            Canvas canvas = new();
            canvas.Children.Add(uiElement);
            Icon = canvas;
            GroupName = group;
            Type = type;
        }
    }
}
