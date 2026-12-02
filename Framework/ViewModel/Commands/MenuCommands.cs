using Emgu.CV;
using Emgu.CV.Structure;

using System;
using System.Diagnostics;
using System.Windows.Input;
using System.Threading.Tasks;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Avalonia.Controls;
using PointCollection = Framework.Model.PointCollection;

using Framework.View;
using Framework.Model;
using Framework.Services;
using Framework.ViewModel.ColorLevels;
using static Framework.Utilities.DrawingHelper;
using static Framework.Utilities.FileHelper;

using Algorithms.Sections;
using Algorithms.Tools;
using Algorithms.Utilities;

namespace Framework.ViewModel.Commands
{
    public class MenuCommands : BaseVM
    {
        private readonly MainVM _mainVM;
        private readonly IImageStore _imageStore;
        private readonly IWindowService _windowService;

        public MenuCommands(MainVM mainVM, IImageStore imageStore, IWindowService windowService)
        {
            _mainVM = mainVM;
            _imageStore = imageStore;
            _windowService = windowService;
        }

        #region Properties
        private Image<Gray, byte> GrayInitialImage
        {
            get => _imageStore.GrayInitialImage;
            set => _imageStore.GrayInitialImage = value;
        }

        private Image<Gray, byte> GrayProcessedImage
        {
            get => _imageStore.GrayProcessedImage;
            set => _imageStore.GrayProcessedImage = value;
        }

        private Image<Bgr, byte> ColorInitialImage
        {
            get => _imageStore.ColorInitialImage;
            set => _imageStore.ColorInitialImage = value;
        }

        private Image<Bgr, byte> ColorProcessedImage
        {
            get => _imageStore.ColorProcessedImage;
            set => _imageStore.ColorProcessedImage = value;
        }

        private PointCollection MouseClickCollection
        {
            get => _imageStore.MouseClickCollection;
        }

        private Point LastMouseClick
        {
            get => _imageStore.LastMouseClick;
        }

        private double ScaleValue
        {
            get => _mainVM.ScaleValue;
            set => _mainVM.ScaleValue = value;
        }
        #endregion

        #region File

        #region Load grayscale image
        private RelayCommand _loadGrayscaleImageCommand;
        public RelayCommand LoadGrayscaleImageCommand
        {
            get
            {
                if (_loadGrayscaleImageCommand == null)
                    _loadGrayscaleImageCommand = new RelayCommand(LoadGrayscaleImage);
                return _loadGrayscaleImageCommand;
            }
        }

        private async void LoadGrayscaleImage(object parameter)
        {
            var image = await AskForImage<Gray>("Select a grayscale picture");
            if (image != null)
            {
                Clear(parameter);
                GrayInitialImage = image;
            }
        }
        #endregion

        #region Load color image
        private ICommand _loadColorImageCommand;
        public ICommand LoadColorImageCommand
        {
            get
            {
                if (_loadColorImageCommand == null)
                    _loadColorImageCommand = new RelayCommand(LoadColorImage);
                return _loadColorImageCommand;
            }
        }

        private async void LoadColorImage(object parameter)
        {
            var image = await AskForImage<Bgr>("Select a color picture");
            if (image != null)
            {
                Clear(parameter);
                ColorInitialImage = image;
            }
        }
        #endregion

        #region Save processed image
        private ICommand _saveProcessedImageCommand;
        public ICommand SaveProcessedImageCommand
        {
            get
            {
                if (_saveProcessedImageCommand == null)
                    _saveProcessedImageCommand = new RelayCommand(SaveProcessedImage);
                return _saveProcessedImageCommand;
            }
        }

        private async void SaveProcessedImage(object parameter)
        {
            if (GrayProcessedImage == null && ColorProcessedImage == null)
            {
                MessageBox.Show("If you want to save your processed image, " +
                    "please load and process an image first!");
                return;
            }

            string imagePath = await SaveFileDialog("image.jpg");
            if (imagePath != null)
            {
                if (GrayProcessedImage != null)
                    SaveImage(GrayProcessedImage, imagePath);
                else
                    SaveImage(ColorProcessedImage, imagePath);
                Process.Start(new ProcessStartInfo(imagePath) { UseShellExecute = true });
            }
        }
        #endregion

        #region Exit
        private ICommand _exitCommand;
        public ICommand ExitCommand
        {
            get
            {
                if (_exitCommand == null)
                    _exitCommand = new RelayCommand(Exit);
                return _exitCommand;
            }
        }

        private void Exit(object parameter)
        {
            UiHelper.Shutdown();
        }
        #endregion

        #endregion

        #region Edit

        #region Remove drawn shapes
        private ICommand _removeDrawnShapesCommand;
        public ICommand RemoveDrawnShapesCommand
        {
            get
            {
                if (_removeDrawnShapesCommand == null)
                    _removeDrawnShapesCommand = new RelayCommand(RemoveDrawnShapes);
                return _removeDrawnShapesCommand;
            }
        }

        private void RemoveDrawnShapes(object parameter)
        {
            foreach (var canvas in parameter as object[] ?? new[] { parameter })
                RemoveUiElements(canvas as Canvas);
        }
        #endregion

        #region Clear initial canvas
        private ICommand _clearInitialCanvasCommand;
        public ICommand ClearInitialCanvasCommand
        {
            get
            {
                if (_clearInitialCanvasCommand == null)
                    _clearInitialCanvasCommand = new RelayCommand(ClearInitialCanvas);
                return _clearInitialCanvasCommand;
            }
        }

        private void ClearInitialCanvas(object parameter)
        {
            RemoveUiElements(parameter as Canvas);

            _imageStore.ClearInitial();
        }
        #endregion

        #region Clear processed canvas
        private ICommand _clearProcessedCanvasCommand;
        public ICommand ClearProcessedCanvasCommand
        {
            get
            {
                if (_clearProcessedCanvasCommand == null)
                    _clearProcessedCanvasCommand = new RelayCommand(ClearProcessedCanvas);
                return _clearProcessedCanvasCommand;
            }
        }

        private void ClearProcessedCanvas(object parameter)
        {
            RemoveUiElements(parameter as Canvas);

            _imageStore.ClearProcessed();
        }
        #endregion

        #region Closing all open windows and clear both canvases
        private ICommand _clearCommand;
        public ICommand ClearCommand
        {
            get
            {
                if (_clearCommand == null)
                    _clearCommand = new RelayCommand(Clear);
                return _clearCommand;
            }
        }

        private void Clear(object parameter)
        {
            _windowService.CloseAllChildWindows();

            ScaleValue = 1;

            var canvases = (object[])parameter;
            ClearInitialCanvas(canvases[0]);
            ClearProcessedCanvas(canvases[1]);
        }
        #endregion

        #endregion

        #region Tools

        #region Magnifier
        private ICommand _magnifierCommand;
        public ICommand MagnifierCommand
        {
            get
            {
                if (_magnifierCommand == null)
                    _magnifierCommand = new RelayCommand(Magnifier);
                return _magnifierCommand;
            }
        }

        private void Magnifier(object parameter)
        {
            if (_windowService.IsMagnifierOpen || IsAreaSelected())
                _windowService.ShowMagnifier();
        }
        #endregion

        #region Visualize color levels

        #region Row color levels
        private ICommand _rowColorLevelsCommand;
        public ICommand RowColorLevelsCommand
        {
            get
            {
                if (_rowColorLevelsCommand == null)
                    _rowColorLevelsCommand = new RelayCommand(RowColorLevels);
                return _rowColorLevelsCommand;
            }
        }

        private void RowColorLevels(object parameter)
        {
            if (_windowService.IsRowColorLevelsOpen || IsAreaSelected())
                _windowService.ShowColorLevels(ColorLevelsType.Row);
        }
        #endregion

        #region Column color levels
        private ICommand _columnColorLevelsCommand;
        public ICommand ColumnColorLevelsCommand
        {
            get
            {
                if (_columnColorLevelsCommand == null)
                    _columnColorLevelsCommand = new RelayCommand(ColumnColorLevels);
                return _columnColorLevelsCommand;
            }
        }

        private void ColumnColorLevels(object parameter)
        {
            if (_windowService.IsColumnColorLevelsOpen || IsAreaSelected())
                _windowService.ShowColorLevels(ColorLevelsType.Column);
        }
        #endregion

        #endregion

        #region Visualize image histogram

        #region Initial image histogram
        private ICommand _histogramInitialImageCommand;
        public ICommand HistogramInitialImageCommand
        {
            get
            {
                if (_histogramInitialImageCommand == null)
                    _histogramInitialImageCommand = new RelayCommand(HistogramInitialImage);
                return _histogramInitialImageCommand;
            }
        }

        private void HistogramInitialImage(object parameter)
        {
            if (!IsImageLoaded())
                return;

            _windowService.ShowHistogram(ImageCanvasType.Initial);
        }
        #endregion

        #region Processed image histogram
        private ICommand _histogramProcessedImageCommand;
        public ICommand HistogramProcessedImageCommand
        {
            get
            {
                if (_histogramProcessedImageCommand == null)
                    _histogramProcessedImageCommand = new RelayCommand(HistogramProcessedImage);
                return _histogramProcessedImageCommand;
            }
        }

        private void HistogramProcessedImage(object parameter)
        {
            if (!IsImageProcessed())
                return;

            _windowService.ShowHistogram(ImageCanvasType.Processed);
        }
        #endregion

        #endregion

        #region Copy image
        private ICommand _copyImageCommand;
        public ICommand CopyImageCommand
        {
            get
            {
                if (_copyImageCommand == null)
                    _copyImageCommand = new RelayCommand(CopyImage);
                return _copyImageCommand;
            }
        }

        private void CopyImage(object parameter)
        {
            if (!IsImageLoaded())
                return;

            ClearProcessedCanvas(parameter);

            if (ColorInitialImage != null)
            {
                ColorProcessedImage = Tools.Copy(ColorInitialImage);
            }
            else if (GrayInitialImage != null)
            {
                GrayProcessedImage = Tools.Copy(GrayInitialImage);
            }
        }
        #endregion

        #region Invert image
        private ICommand _invertImageCommand;
        public ICommand InvertImageCommand
        {
            get
            {
                if (_invertImageCommand == null)
                    _invertImageCommand = new RelayCommand(InvertImage);
                return _invertImageCommand;
            }
        }

        private void InvertImage(object parameter)
        {
            if (!IsImageLoaded())
                return;

            ClearProcessedCanvas(parameter);

            if (GrayInitialImage != null)
            {
                GrayProcessedImage = Tools.Invert(GrayInitialImage);
            }
            else if (ColorInitialImage != null)
            {
                ColorProcessedImage = Tools.Invert(ColorInitialImage);
            }
        }
        #endregion

        #region Convert color image to grayscale image
        private ICommand _convertImageToGrayscaleCommand;
        public ICommand ConvertImageToGrayscaleCommand
        {
            get
            {
                if (_convertImageToGrayscaleCommand == null)
                    _convertImageToGrayscaleCommand = new RelayCommand(ConvertImageToGrayscale);
                return _convertImageToGrayscaleCommand;
            }
        }

        private void ConvertImageToGrayscale(object parameter)
        {
            if (!IsImageLoaded())
                return;

            if (GrayInitialImage != null)
            {
                MessageBox.Show("It is possible to convert only color images!");
                return;
            }

            ClearProcessedCanvas(parameter);

            GrayProcessedImage = Tools.Convert(ColorInitialImage);
        }
        #endregion

        #endregion

        #region Pointwise operations

        #region Contrast and brightness
        private ICommand _contrastAndBrightnessCommand;
        public ICommand ContrastAndBrightnessCommand
        {
            get
            {
                if (_contrastAndBrightnessCommand == null)
                    _contrastAndBrightnessCommand = new RelayCommand(ContrastAndBrightness);
                return _contrastAndBrightnessCommand;
            }
        }

        private async void ContrastAndBrightness(object parameter)
        {
            if (!IsImageLoaded())
                return;

            var window = new DialogWindow(_mainVM, new List<string> { "Alpha (contrast):", "Beta (brightness):" });
            await window.ShowDialog();

            List<double> values = window.GetValues();
            if (values == null)
                return;

            double alpha = values[0];
            double beta = values[1];

            if (alpha <= 0)
            {
                MessageBox.Show("Alpha must be strictly positive!");
                return;
            }

            ClearProcessedCanvas(parameter);

            byte[] lut = PointwiseOperations.ContrastAndBrightnessLUT(alpha, beta);

            if (GrayInitialImage != null)
            {
                GrayProcessedImage = PointwiseOperations.ApplyLUT(GrayInitialImage, lut);
            }
            else if (ColorInitialImage != null)
            {
                ColorProcessedImage = PointwiseOperations.ApplyLUT(ColorInitialImage, lut);
            }
        }
        #endregion

        #region Gamma operator
        private ICommand _gammaOperatorCommand;
        public ICommand GammaOperatorCommand
        {
            get
            {
                if (_gammaOperatorCommand == null)
                    _gammaOperatorCommand = new RelayCommand(GammaOperator);
                return _gammaOperatorCommand;
            }
        }

        private async void GammaOperator(object parameter)
        {
            if (!IsImageLoaded())
                return;

            var window = new DialogWindow(_mainVM, new List<string> { "Gamma:" });
            await window.ShowDialog();

            List<double> values = window.GetValues();
            if (values == null)
                return;

            double gamma = values[0];

            if (gamma <= 0)
            {
                MessageBox.Show("Gamma must be strictly positive!");
                return;
            }

            ClearProcessedCanvas(parameter);

            byte[] lut = PointwiseOperations.GammaLUT(gamma);

            if (GrayInitialImage != null)
            {
                GrayProcessedImage = PointwiseOperations.ApplyLUT(GrayInitialImage, lut);
            }
            else if (ColorInitialImage != null)
            {
                ColorProcessedImage = PointwiseOperations.ApplyLUT(ColorInitialImage, lut);
            }
        }
        #endregion

        #endregion

        #region Thresholding

        #region Otsu threshold
        private ICommand _otsuThresholdCommand;
        public ICommand OtsuThresholdCommand
        {
            get
            {
                if (_otsuThresholdCommand == null)
                    _otsuThresholdCommand = new RelayCommand(OtsuThreshold);
                return _otsuThresholdCommand;
            }
        }

        private void OtsuThreshold(object parameter)
        {
            if (!IsImageLoaded())
                return;

            if (GrayInitialImage == null)
            {
                MessageBox.Show("Otsu threshold works only on grayscale images!");
                return;
            }

            ClearProcessedCanvas(parameter);

            int threshold = Thresholding.OtsuThreshold(GrayInitialImage);
            GrayProcessedImage = Thresholding.Binarize(GrayInitialImage, threshold);

            MessageBox.Show($"Otsu threshold: T = {threshold}");
        }
        #endregion

        #region Max entropy threshold
        private ICommand _maxEntropyThresholdCommand;
        public ICommand MaxEntropyThresholdCommand
        {
            get
            {
                if (_maxEntropyThresholdCommand == null)
                    _maxEntropyThresholdCommand = new RelayCommand(MaxEntropyThreshold);
                return _maxEntropyThresholdCommand;
            }
        }

        private void MaxEntropyThreshold(object parameter)
        {
            if (!IsImageLoaded())
                return;

            if (GrayInitialImage == null)
            {
                MessageBox.Show("MaxEntropy threshold works only on grayscale images!");
                return;
            }

            ClearProcessedCanvas(parameter);

            int threshold = Thresholding.MaxEntropyThreshold(GrayInitialImage);
            GrayProcessedImage = Thresholding.Binarize(GrayInitialImage, threshold);

            MessageBox.Show($"MaxEntropy threshold: T = {threshold}");
        }
        #endregion

        #endregion

        #region Filters

        #region Custom filter
        private ICommand _separableFilterCommand;
        public ICommand SeparableFilterCommand
        {
            get
            {
                if (_separableFilterCommand == null)
                    _separableFilterCommand = new RelayCommand(SeparableFilter);
                return _separableFilterCommand;
            }
        }

        private void SeparableFilter(object parameter)
        {
            // the image is filtered with v, then the result is filtered with v transposed
            double[,] v = { { 0.25, 0.5, 0.25 } };
            double[,] vT = { { 0.25 }, { 0.5 }, { 0.25 } };

            CustomFilter(parameter, v, vT);
        }

        private ICommand _squareFilterCommand;
        public ICommand SquareFilterCommand
        {
            get
            {
                if (_squareFilterCommand == null)
                    _squareFilterCommand = new RelayCommand(SquareFilter);
                return _squareFilterCommand;
            }
        }

        private void SquareFilter(object parameter)
        {
            double[,] mask =
            {
                { 0.1, 0.1, 0.1 },
                { 0.1, 0.2, 0.1 },
                { 0.1, 0.1, 0.1 }
            };

            CustomFilter(parameter, mask);
        }

        private ICommand _sharpeningFilterCommand;
        public ICommand SharpeningFilterCommand
        {
            get
            {
                if (_sharpeningFilterCommand == null)
                    _sharpeningFilterCommand = new RelayCommand(SharpeningFilter);
                return _sharpeningFilterCommand;
            }
        }

        private void SharpeningFilter(object parameter)
        {
            double[,] mask =
            {
                {  0, -1,  0 },
                { -1,  5, -1 },
                {  0, -1,  0 }
            };

            CustomFilter(parameter, mask);
        }

        private void CustomFilter(object parameter, params double[][,] masks)
        {
            if (!IsImageLoaded())
                return;

            if (GrayInitialImage == null)
            {
                MessageBox.Show("Custom filter works only on grayscale images!");
                return;
            }

            ClearProcessedCanvas(parameter);

            Image<Gray, byte> result = GrayInitialImage;
            foreach (double[,] mask in masks)
                result = Filters.ApplyFilter(result, mask);

            GrayProcessedImage = result;
        }
        #endregion

        #region Gaussian filter
        private ICommand _gaussianFilterCommand;
        public ICommand GaussianFilterCommand
        {
            get
            {
                if (_gaussianFilterCommand == null)
                    _gaussianFilterCommand = new RelayCommand(GaussianFilter);
                return _gaussianFilterCommand;
            }
        }

        private async void GaussianFilter(object parameter)
        {
            if (!IsImageLoaded())
                return;

            var window = new DialogWindow(_mainVM, new List<string> { "Sigma X:", "Sigma Y:" });
            await window.ShowDialog();

            List<double> values = window.GetValues();
            if (values == null)
                return;

            double sigmaX = values[0], sigmaY = values[1];
            if (sigmaX <= 0 || sigmaY <= 0)
            {
                MessageBox.Show("Sigma must be strictly positive!");
                return;
            }

            ClearProcessedCanvas(parameter);

            if (GrayInitialImage != null)
                GrayProcessedImage = Filters.GaussFiltering(GrayInitialImage, sigmaX, sigmaY);
            else if (ColorInitialImage != null)
                ColorProcessedImage = Filters.GaussFiltering(ColorInitialImage, sigmaX, sigmaY);
        }
        #endregion

        #region Median filter
        private ICommand _medianFilterCommand;
        public ICommand MedianFilterCommand
        {
            get
            {
                if (_medianFilterCommand == null)
                    _medianFilterCommand = new RelayCommand(MedianFilter);
                return _medianFilterCommand;
            }
        }

        private async void MedianFilter(object parameter)
        {
            if (!IsImageLoaded())
                return;

            if (GrayInitialImage == null)
            {
                MessageBox.Show("Median filter works only on grayscale images!");
                return;
            }

            var window = new DialogWindow(_mainVM, new List<string> { "Mask size:" });
            await window.ShowDialog();

            List<double> values = window.GetValues();
            if (values == null)
                return;

            int l = (int)values[0];
            if (l < 1 || l / 2 >= Math.Min(GrayInitialImage.Width, GrayInitialImage.Height))
            {
                MessageBox.Show("Mask size must be positive and smaller than the image!");
                return;
            }

            ClearProcessedCanvas(parameter);

            GrayProcessedImage = Filters.MedianFiltering(GrayInitialImage, l);
        }
        #endregion

        #region Average filter
        private ICommand _averageFilterCommand;
        public ICommand AverageFilterCommand
        {
            get
            {
                if (_averageFilterCommand == null)
                    _averageFilterCommand = new RelayCommand(AverageFilter);
                return _averageFilterCommand;
            }
        }

        private async void AverageFilter(object parameter)
        {
            if (!IsImageLoaded())
                return;

            var window = new DialogWindow(_mainVM, new List<string> { "Height (h):", "Width (w):" });
            await window.ShowDialog();

            List<double> values = window.GetValues();
            if (values == null)
                return;

            int h = (int)values[0];
            int w = (int)values[1];
            if (h < 1 || w < 1)
            {
                MessageBox.Show("Mask size must be positive!");
                return;
            }

            ClearProcessedCanvas(parameter);

            if (GrayInitialImage != null)
                GrayProcessedImage = Filters.AverageFilter(GrayInitialImage, h, w);
            else if (ColorInitialImage != null)
                ColorProcessedImage = Filters.AverageFilter(ColorInitialImage, h, w);
        }
        #endregion

        
        #endregion

        

        #region Morphological operations

        #region Region filling
        private ICommand _regionFillingCommand;
        public ICommand RegionFillingCommand
        {
            get
            {
                if (_regionFillingCommand == null)
                    _regionFillingCommand = new RelayCommand(RegionFilling);
                return _regionFillingCommand;
            }
        }

        private void RegionFilling(object parameter)
        {
            if (!IsImageLoaded())
                return;

            if (GrayInitialImage == null)
            {
                MessageBox.Show("Region filling works only on grayscale (binary) images!");
                return;
            }

            if (MouseClickCollection.Count == 0)
            {
                MessageBox.Show("Please select the seeds first (left click inside the regions)!");
                return;
            }

            var canvases = (object[])parameter;
            var initialCanvas = canvases[0] as Canvas;

            ClearProcessedCanvas(canvases[1]);
            RemoveUiElements<Avalonia.Controls.Shapes.Ellipse>(initialCanvas);

            var seeds = new List<System.Drawing.Point>();
            foreach (Point click in MouseClickCollection)
            {
                seeds.Add(new System.Drawing.Point((int)click.X, (int)click.Y));

                var dot = DrawEllipse(initialCanvas, click, 4, 4, 1, Brushes.Red, ScaleValue);
                dot.Fill = Brushes.Red;
            }

            GrayProcessedImage = MorphologicalOperations.RegionFilling(GrayInitialImage, seeds);
        }
        #endregion

        #endregion

        #region Geometric transformations
        #endregion

        #region Segmentation
        #endregion

        #region Use processed image as initial image
        private ICommand _useProcessedImageAsInitialImageCommand;
        public ICommand UseProcessedImageAsInitialImageCommand
        {
            get
            {
                if (_useProcessedImageAsInitialImageCommand == null)
                    _useProcessedImageAsInitialImageCommand = new RelayCommand(UseProcessedImageAsInitialImage);
                return _useProcessedImageAsInitialImageCommand;
            }
        }

        private void UseProcessedImageAsInitialImage(object parameter)
        {
            if (!IsImageProcessed())
                return;

            var canvases = (object[])parameter;

            ClearInitialCanvas(canvases[0]);

            if (GrayProcessedImage != null)
            {
                GrayInitialImage = GrayProcessedImage;
            }
            else if (ColorProcessedImage != null)
            {
                ColorInitialImage = ColorProcessedImage;
            }

            ClearProcessedCanvas(canvases[1]);
        }
        #endregion

        #region Helpers
        private async Task<Image<TColor, byte>> AskForImage<TColor>(string dialogTitle)
            where TColor : struct, IColor
        {
            _windowService.CloseAllChildWindows();

            string fileName = await LoadFileDialog(dialogTitle);
            return fileName != null ? ReadImage<TColor>(fileName) : null;
        }

        private static Image<TColor, byte> ReadImage<TColor>(string fileName)
            where TColor : struct, IColor
        {
            try
            {
                return LoadImage<TColor>(fileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"The image could not be opened:\n{fileName}\n\n{ex.Message}");
                return null;
            }
        }

        private bool IsImageLoaded()
        {
            if (GrayInitialImage != null || ColorInitialImage != null)
                return true;

            MessageBox.Show("Please add an image!");
            return false;
        }

        private bool IsImageProcessed()
        {
            if (GrayProcessedImage != null || ColorProcessedImage != null)
                return true;

            MessageBox.Show("Please process an image first!");
            return false;
        }

        private bool IsAreaSelected()
        {
            if (!IsImageLoaded())
                return false;

            if (MouseClickCollection.Count > 0)
                return true;

            MessageBox.Show("Please select an area first!");
            return false;
        }
        #endregion
    }
}