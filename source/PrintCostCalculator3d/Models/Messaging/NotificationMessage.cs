namespace PrintCostCalculator3d.Models.Messaging
{
    public class NotificationMessage
    {
        #region Properties
        public object Content { get; set; }
        public string Notification { get; set; }
        #endregion

        #region Constructor
        public NotificationMessage(object content, string notification)
        {
            Content = content;
            Notification = notification;
        }
        #endregion
    }
}
