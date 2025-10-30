using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Kulki
{
    public enum BallType { Sheep, Wolf }
    public class Ball
    {
        public double X { get; private set; }
        public double Y { get; private set; }
        public double Vx { get; set; } 
        public double Vy { get; set; }
        private Ellipse Ellipse;
        private bool isRunning;
        public BallType Type { get; private set; }
        public bool IsAlive { get; private set; } = true;
        public List<Ball> allBalls { get; set; }
        public Ball wolfRef;
        private static readonly object _lock = new object();
        private static Random rand = new Random();
        private double canvasWidth;
        private double canvasHeight;
        private static int liveBallThreads = 0;
        public static int LiveBallThreads => liveBallThreads;

        public Ball(double x, double y, Ellipse e, BallType type, List<Ball> allBalls = null, Ball wolf = null, double canvasWidth = 800, double canvasHeight = 450)
        {
            this.X = x;
            this.Y = y;
            Type = type;
            Ellipse = e;
            this.allBalls = allBalls;
            this.wolfRef = wolf;
            if (type == BallType.Sheep)
            {
                Vx = rand.NextDouble() * 2 - 1;
                Vy = rand.NextDouble() * 2 - 1;
            }
            else
            {
                Vx = 0;
                Vy = 0;
            }
            this.canvasWidth = canvasWidth;
            this.canvasHeight = canvasHeight;
        }

        private void livecycle(object state)
        {
            Interlocked.Increment(ref liveBallThreads);
            try
            {
                isRunning = true;
                while (isRunning && IsAlive)
                {
                    if (Type == BallType.Sheep)
                        SheepLogic();
                    else
                        WolfLogic();
                    reDraw();
                    Thread.Sleep(10);
                }

            }
            finally
            {
                Interlocked.Decrement(ref liveBallThreads);
                try
                {
                    Ellipse.Dispatcher.Invoke(() =>
                    {
                        var parent = Ellipse.Parent as Canvas;
                        if (parent != null)
                            parent.Children.Remove(Ellipse);
                    });
                }
                catch (System.Threading.Tasks.TaskCanceledException)
                {

                }
                catch (System.InvalidOperationException)
                {

                }
            }
        }
        private static SemaphoreSlim drawSemaphore = new SemaphoreSlim(1);
        private static SemaphoreSlim removeSemaphore = new SemaphoreSlim(1);


        private void reDraw()
        {
            if (!IsAlive) return; 

            drawSemaphore.Wait();
            try
            {
                Ellipse.Dispatcher.Invoke(() =>
                {
                    Canvas.SetLeft(Ellipse, X);
                    Canvas.SetTop(Ellipse, Y);
                });
            }
            finally
            {
                drawSemaphore.Release();
            }
        }

        public void checkCollisions()
        {
            if (Type != BallType.Sheep || allBalls == null) return;
            double radius = 0;
            Ellipse.Dispatcher.Invoke(() =>
            {
                radius = Ellipse.Width / 2.0;
                Ellipse.Stroke = Brushes.Black;
            });
            lock (_lock)
            {
                foreach (var other in allBalls)
                {
                    if (other == this || other.Type != BallType.Sheep || !other.IsAlive)
                        continue;
                    double otherRadius = 0;
                    other.Ellipse.Dispatcher.Invoke(() =>
                    {
                        otherRadius = other.Ellipse.Width / 2.0;
                        other.Ellipse.Stroke = Brushes.Black;
                    });
                    double dx = other.X - X;
                    double dy = other.Y - Y;
                    double dist = Math.Sqrt(dx * dx + dy * dy);
                    double minDist = radius + otherRadius;
                    if (dist < minDist && dist > 0.1)
                    {
                        double overlap = 0.5 * (minDist - dist + 0.01);
                        double nx = dx / dist;
                        double ny = dy / dist;
                        X -= nx * overlap;
                        Y -= ny * overlap;
                        other.X += nx * overlap;
                        other.Y += ny * overlap;

                        double tx = -ny;
                        double ty = nx;
                        double v1n = Vx * nx + Vy * ny;
                        double v1t = Vx * tx + Vy * ty;
                        double v2n = other.Vx * nx + other.Vy * ny;
                        double v2t = other.Vx * tx + other.Vy * ty;
                        double temp = v1n;
                        v1n = v2n;
                        v2n = temp;
                        Vx = v1n * nx + v1t * tx;
                        Vy = v1n * ny + v1t * ty;
                        other.Vx = v2n * nx + v2t * tx;
                        other.Vy = v2n * ny + v2t * ty;


                    }
                }
            }
        }
        public void Kill()
        {
            isRunning = false;
            IsAlive = false;

            removeSemaphore.Wait();
            drawSemaphore.Wait();

            try
            {
                Ellipse.Dispatcher.Invoke(() =>
                {
                    var parent = Ellipse.Parent as Canvas;
                    if (parent != null)
                        parent.Children.Remove(Ellipse);
                });

                lock (_lock)
                {
                    if (allBalls != null && allBalls.Contains(this))
                        allBalls.Remove(this);
                }
            }
            finally
            {
                drawSemaphore.Release();
                removeSemaphore.Release();
            }
        }



        public void SheepLogic()
        {
            double speedMultiplier = 1.0;
            if (wolfRef != null && wolfRef.IsAlive)
            {
                double dx = X - wolfRef.X;
                double dy = Y - wolfRef.Y;
                double dist = Math.Sqrt(dx * dx + dy * dy);
                if (dist < 1) dist = 1;

                if (dist < 20)
                {
                    double sheepToWolfX = wolfRef.X - X;
                    double sheepToWolfY = wolfRef.Y - Y;
                    double dot = Vx * sheepToWolfX + Vy * sheepToWolfY;
                    if (dot > 0)
                    {
                        Kill();
                        return;
                    }
                    else
                    {
                        Kill();
                        return;
                    }
                }
                else if (dist < 120)
                {
                    speedMultiplier = (dist < 80) ? 1.7 : 1.3;

                    Vx = (dx / dist) * speedMultiplier;
                    Vy = (dy / dist) * speedMultiplier;
                }
            }
            checkCollisions();
            updatePosition();
        }


        public void WolfLogic()
        {
            Ball nearestSheep = null;
            double minDist = double.MaxValue;
            lock (_lock)
            {
                foreach (var b in allBalls)
                {
                    if (b.Type == BallType.Sheep && b.IsAlive)
                    {
                        double dx = b.X - X;
                        double dy = b.Y - Y;
                        double dist = Math.Sqrt(dx * dx + dy * dy);
                        if (dist < minDist)
                        {
                            minDist = dist;
                            nearestSheep = b;
                        }
                    }
                }
            }
            if (nearestSheep != null)
            {
                double dx = nearestSheep.X - X;
                double dy = nearestSheep.Y - Y;
                double dist = Math.Sqrt(dx * dx + dy * dy);
                if (dist < 1) dist = 1;
                Vx = (dx / dist) * 2.8;
                Vy = (dy / dist) * 2.8;
            }
            updatePosition();
        }

        public void updatePosition()
        {
            X += Vx;
            Y += Vy;
            double radius = 0;
            Ellipse.Dispatcher.Invoke(() =>
            {
                radius = Ellipse.Width / 2.0;
            });

            if (X < 0)
            {
                X = 0;
                Vx = -Vx;
            }
            else if (X + (2 * radius) > canvasWidth)
            {
                X = canvasWidth - (2 * radius);
                Vx = -Vx;
            }
            if (Y < 0)
            {
                Y = 0;
                Vy = -Vy;
            }
            else if (Y + (2 * radius) > canvasHeight)
            {
                Y = canvasHeight - (2 * radius);
                Vy = -Vy;
            }
        }

        public void Start()
        {
            System.Threading.ThreadPool.QueueUserWorkItem(livecycle);
        }

        public void Stop()
        {
            isRunning = false;
            IsAlive = false;
        }
    }
}
