global using System;
global using System.Diagnostics;
global using System.Runtime.Versioning;
global using PrintCostCalculator3d.Utilities;
global using PrintCostCalculator3d.Models.Dispatch;
global using PrintCostCalculator3d.Models.EventLogger;
global using AndreasReitberger.Print3d.Enums;
global using AndreasReitberger.Print3d.SQLite;
global using AndreasReitberger.Print3d.SQLite.CalculationAdditions;
global using AndreasReitberger.Print3d.SQLite.FileAdditions;
global using AndreasReitberger.Print3d.SQLite.WorkstepAdditions;
global using CommunityToolkit.Mvvm.ComponentModel;

global using DatabaseHandler = PrintCostCalculator3d.Models.Database.DatabaseHandler;
global using PrintCalculator3d = AndreasReitberger.Print3d.SQLite.PrintCalculator3d;
global using Calculator3dExporter = AndreasReitberger.Print3d.SQLite.Calculator3dExporter;
global using RelayCommand = CommunityToolkit.Mvvm.Input.RelayCommand;
