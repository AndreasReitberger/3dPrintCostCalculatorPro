global using System;
global using System.Diagnostics;
global using System.Runtime.Versioning;
global using PrintCostCalculator3d.Utilities;
global using PrintCostCalculator3d.Models.Dispatch;
global using PrintCostCalculator3d.Models.EventLogger;
global using AndreasReitberger.Print3d.Core.Enums;
global using AndreasReitberger.Print3d.SQLite;
global using AndreasReitberger.Print3d.SQLite.CalculationAdditions;
global using AndreasReitberger.Print3d.SQLite.WorkstepAdditions;
global using CommunityToolkit.Mvvm.ComponentModel;

global using DatabaseHandler = PrintCostCalculator3d.Models.Database.DatabaseHandler;
global using Gcode = AndreasReitberger.Parser.Gcode.Gcode;
global using AndreasReitberger.Print3d.SQLite.Extension;
global using Calculator3dExporter = PrintCostCalculator3d.Models.Exporter.CalculationFile;
global using RelayCommand = CommunityToolkit.Mvvm.Input.RelayCommand;
