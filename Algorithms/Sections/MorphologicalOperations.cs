using System.Collections.Generic;
using System.Drawing;
using Emgu.CV;
using Emgu.CV.Structure;

namespace Algorithms.Sections
{
    public class MorphologicalOperations
    {
        #region Region filling
        private const byte White = 255;
        private const byte Black = 0;

        private static readonly int[] Dy = { 0, -1, 1, 0, 0 };
        private static readonly int[] Dx = { 0, 0, 0, -1, 1 };

        public static Image<Gray, byte> RegionFilling(Image<Gray, byte> inputImage, List<Point> seeds)
        {
            Image<Gray, byte> A = Binarize(inputImage);

            Image<Gray, byte> X = new Image<Gray, byte>(A.Size);
            foreach (Point seed in seeds)
            {
                bool insideImage = seed.X >= 0 && seed.Y >= 0 && seed.X < A.Width && seed.Y < A.Height;
                if (insideImage)
                    X.Data[seed.Y, seed.X, 0] = White;
            }

            while (true)
            {
                Image<Gray, byte> nextX = AndNot(Dilation(X), A);

                if (AreEqual(nextX, X))
                    break;

                X = nextX;
            }

            return Or(X, A);
        }

        private static Image<Gray, byte> Binarize(Image<Gray, byte> image)
        {
            Image<Gray, byte> result = new Image<Gray, byte>(image.Size);
            for (int y = 0; y < image.Height; ++y)
                for (int x = 0; x < image.Width; ++x)
                    result.Data[y, x, 0] = image.Data[y, x, 0] > 127 ? White : Black;
            return result;
        }

        private static Image<Gray, byte> Dilation(Image<Gray, byte> image)
        {
            Image<Gray, byte> result = new Image<Gray, byte>(image.Size);

            for (int y = 0; y < image.Height; ++y)
            {
                for (int x = 0; x < image.Width; ++x)
                {
                    for (int k = 0; k < Dy.Length; ++k)
                    {
                        int ny = y + Dy[k];
                        int nx = x + Dx[k];

                        bool insideImage = ny >= 0 && nx >= 0 && ny < image.Height && nx < image.Width;
                        if (insideImage && image.Data[ny, nx, 0] == White)
                        {
                            result.Data[y, x, 0] = White;
                            break;
                        }
                    }
                }
            }
            return result;
        }

        private static Image<Gray, byte> AndNot(Image<Gray, byte> X, Image<Gray, byte> A)
        {
            Image<Gray, byte> result = new Image<Gray, byte>(X.Size);
            for (int y = 0; y < X.Height; ++y)
                for (int x = 0; x < X.Width; ++x)
                    if (X.Data[y, x, 0] == White && A.Data[y, x, 0] == Black)
                        result.Data[y, x, 0] = White;
            return result;
        }

        private static Image<Gray, byte> Or(Image<Gray, byte> X, Image<Gray, byte> A)
        {
            Image<Gray, byte> result = new Image<Gray, byte>(X.Size);
            for (int y = 0; y < X.Height; ++y)
                for (int x = 0; x < X.Width; ++x)
                    if (X.Data[y, x, 0] == White || A.Data[y, x, 0] == White)
                        result.Data[y, x, 0] = White;
            return result;
        }

        private static bool AreEqual(Image<Gray, byte> first, Image<Gray, byte> second)
        {
            for (int y = 0; y < first.Height; ++y)
                for (int x = 0; x < first.Width; ++x)
                    if (first.Data[y, x, 0] != second.Data[y, x, 0])
                        return false;
            return true;
        }
        #endregion
    }
}
