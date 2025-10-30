using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Kulki
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        List<Ball> balls = new List<Ball>();
        Ball wolf;
        Random rand = new Random();
        private bool isRunning = false;
        private DispatcherTimer threadTimer;
        public MainWindow()
        {
            InitializeComponent();
            threadTimer = new DispatcherTimer();
            threadTimer.Interval = TimeSpan.FromMilliseconds(500);
           
            threadTimer.Start();
        }



       

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            if (isRunning)
            {
                foreach (var b in balls) b.Stop();
                wolf?.Stop();
                isRunning = false;
                StartButton.Content = "Start";
            }
            else
            {
                foreach (var b in balls) b.Stop();
                balls.Clear();
                GameCanvas.Children.Clear();
                GameCanvas.UpdateLayout();
                double canvasWidth = GameCanvas.ActualWidth;
                double canvasHeight = GameCanvas.ActualHeight;
                if (canvasWidth == 0 || canvasHeight == 0) { canvasWidth = 750; canvasHeight = 350; }
                int sheepCount = rand.Next(5, 16);

                for (int i = 0; i < sheepCount; i++)
                {
                    double x = rand.Next(20, (int)(canvasWidth - 20));
                    double y = rand.Next(20, (int)(canvasHeight - 20));
                    var ellipse = new Ellipse { Width = 20, Height = 20, Fill = Brushes.White, Stroke = Brushes.Black };
                    GameCanvas.Children.Add(ellipse);
                    Canvas.SetLeft(ellipse, x);
                    Canvas.SetTop(ellipse, y);
                    var sheep = new Ball(x, y, ellipse, BallType.Sheep, balls, null, canvasWidth, canvasHeight);
                    balls.Add(sheep);
                }

                double wx = rand.Next(20, (int)(canvasWidth - 20));
                double wy = rand.Next(20, (int)(canvasHeight - 20));
                var wolfEllipse = new Ellipse { Width = 24, Height = 24, Fill = Brushes.Gray, Stroke = Brushes.Black };
                GameCanvas.Children.Add(wolfEllipse);
                Canvas.SetLeft(wolfEllipse, wx);
                Canvas.SetTop(wolfEllipse, wy);
                wolf = new Ball(wx, wy, wolfEllipse, BallType.Wolf, balls, null, canvasWidth, canvasHeight);

                foreach (var b in balls) b.wolfRef = wolf;
                wolf.Start();
                foreach (var b in balls) b.Start();
                isRunning = true;
                StartButton.Content = "Stop";
            }
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            foreach (var b in balls) b.Stop();
            wolf?.Stop();
            base.OnClosing(e);
        }
    }
}