using log4net;
using MahApps.Metro.Controls.Dialogs;
using System;
using System.Windows.Input;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
#if enableWebCam
//using LibVLCSharp.Shared;
#endif

namespace PrintCostCalculator3d.ViewModels
{
    class WebCamStreamViewModel : ViewModelBase
    {
        //bool enableWebCam = false;
       
        
        #region Variables

        #if enableWebCam
        LibVLC LibVLC;
        #endif

        #endregion

        #region Properties
        string _uri;
        public string Uri
        {
            get => _uri;
            set
            {
                if (value == _uri)
                    return;

                _uri = value;
                OnPropertyChanged();
            }
        }

        #if enableWebcam
        MediaPlayer _mediaPlayer;
        public MediaPlayer MediaPlayer
        {
            get => _mediaPlayer;
            set
            {
                if (_mediaPlayer == value)
                    return;
                _mediaPlayer = value;
                OnPropertyChanged();
            }
        }
        #endif
        #endregion

        #region Constructor
        public WebCamStreamViewModel(int tabId, string uri = null)
        {
            this.Uri = uri;
        }
        #endregion

        #region ICommands
#region WebCam
#if enableWebcam
        public ICommand StartWebCamStreamCommand
        {
            get => new RelayCommand(p => StartWebCamStreamAction());
        }
        async void StartWebCamStreamAction()
        {
            try
            {
                if (!string.IsNullOrEmpty(Uri))
                {
                    if (LibVLC == null)
                    {
                        Core.Initialize();
                        LibVLC = new LibVLC();
                        MediaPlayer = new MediaPlayer(LibVLC);
                    }
                    else
                    {
                        MediaPlayer = new MediaPlayer(LibVLC);
                    }
                    if (!MediaPlayer.IsPlaying)
                    {
                        MediaPlayer.Play(new Media(LibVLC, Uri, FromType.FromLocation));

                        OnPropertyChanged(nameof(MediaPlayer));
                    }
                    
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }
        
        public ICommand StopWebCamStreamCommand
        {
            get => new RelayCommand(p => StopWebCamStreamAction());
        }
        async void StopWebCamStreamAction()
        {
            try
            {
                if (MediaPlayer.IsPlaying)
                {
                    MediaPlayer.Stop();

                    OnPropertyChanged(nameof(MediaPlayer));
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }
        public ICommand InitializeViewModelCommand
        {
            get => new RelayCommand(p => InitializeViewModelAction());
        }
        async void InitializeViewModelAction()
        {
            try
            {
                Core.Initialize();
                LibVLC = new LibVLC();
                if (!string.IsNullOrEmpty(Uri))
                {
                    StartWebCamStreamAction();
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }
        #endif
        #endregion
        #endregion

        #region Events
        public void OnClose()
        {

        }
        #endregion

        #region Methods
        public void OnViewVisible()
        {

        }

        public void OnViewHide()
        {

        }
        #endregion
    }
}
