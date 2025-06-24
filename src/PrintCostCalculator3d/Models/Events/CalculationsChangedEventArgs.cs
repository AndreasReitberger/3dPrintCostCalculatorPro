using AndreasReitberger.Print3d.SQLite;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace PrintCostCalculator3d.Models.Events
{
    public class CalculationsChangedEventArgs : EventArgs
    {
        public List<Calculation3d> NewItems { get; set; } = [];
        public List<Calculation3d> OldItems { get; set; } = [];
        public NotifyCollectionChangedAction Action { get; set; } = NotifyCollectionChangedAction.Add;
        public ObservableCollection<Calculation3d> Calculations { get; set; } = [];
    }
}
