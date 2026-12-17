namespace PrintCostCalculator3d.Utilities
{
    /// <summary>
    /// Source: https://thecolorofcode.com/blog/never-miss-a-wpf-binding-error/
    /// </summary>
    public class BindingErrorListener : TraceListener
    {
        private readonly Action<string> _errorHandler;

        public BindingErrorListener(Action<string> errorHandler)
        {
            _errorHandler = errorHandler;
            TraceSource bindingTrace = PresentationTraceSources
                .DataBindingSource;

            bindingTrace.Listeners.Add(this);
            bindingTrace.Switch.Level = SourceLevels.Error;
        }

        public override void WriteLine(string? message)
        {
            if (message is not null)
                _errorHandler(message);
        }

        public override void Write(string? message)
        {
        }
    }
}
