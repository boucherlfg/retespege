using System;
using System.Runtime.CompilerServices;

namespace Frigga
{
    /// <summary>
    /// 32-bit random number generator intended for floating point numbers with 64-bit state (xoroshiro64*).
    /// </summary>
    public class RandomXoroshiro64SMutable : Random
    {
        private const double Unit = 1.0 / (1UL << 32);

        private readonly Xoroshiro64SMutable _algorithm;
        
        /// <summary>
        /// Creates a new instance.
        /// </summary>
        /// <param name="seed">Seed value.</param>
        public RandomXoroshiro64SMutable(int seed)
        {
            _algorithm = new Xoroshiro64SMutable(seed);
        }
        
        /// <summary>
        /// Sets the seed for the random number generator.
        /// </summary>
        /// <param name="seed"></param>
        public void SetSeed(long seed)
        {
            _algorithm.SetSeed(seed);
        }
        
        /// <summary>
        /// Returns random value between 0 and specified number (not inclusive).
        /// </summary>
        /// <param name="upperLimit">One more than the maximum value.</param>
        public override int Next(int upperLimit)
        {
            if (upperLimit < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(upperLimit), "Upper limit cannot be less than 1.");
            }

            return (int)(NextDouble() * upperLimit);
        }

        /// <summary>
        /// Returns random value in specified range.
        /// </summary>
        /// <param name="lowerLimit">Minimum value.</param>
        /// <param name="upperLimit">One more than the maximum value.</param>
        public override int Next(int lowerLimit, int upperLimit)
        {
            if (lowerLimit >= upperLimit)
            {
                throw new ArgumentOutOfRangeException(nameof(lowerLimit),
                    "Lower limit cannot be less or equal to upper limit.");
            }

            long spread = (long)upperLimit - lowerLimit;
            var unadjusted = (long)(NextDouble() * spread);
            return (int)(unadjusted + lowerLimit);
        }

        /// <summary>
        /// Returns random 32-bit integer.
        /// </summary>
        public override int Next()
        {
            return _algorithm.Next();
        }

        /// <summary>
        /// Returns random number between 0 and 1 (not inclusive).
        /// </summary>
        public override double NextDouble()
        {
            return (UInt32)_algorithm.Next() * Unit; // from 32-bit integer
        }

        /// <summary>
        /// Fills buffer with random numbers.
        /// </summary>
        /// <param name="buffer">Buffer to fill.</param>
        public override void NextBytes(byte[] buffer)
        {
            if (buffer == null)
            {
                throw new ArgumentNullException(nameof(buffer), "Buffer cannot be null.");
            }

            byte[] bufferRnd = Array.Empty<byte>();
            int r = 4;
            for (int i = 0; i < buffer.Length; i++)
            {
                if (r == 4)
                {
                    // get next 4 bytes
                    bufferRnd = BitConverter.GetBytes(_algorithm.Next());
                    r = 0;
                }

                buffer[i] = bufferRnd[r];
                r++;
            }
        }
    }

    /// <summary>
    /// 32-bit random number generator intended for floating point numbers with 64-bit state (xoroshiro64*).
    /// </summary>
    /// <remarks>http://prng.di.unimi.it/xoroshiro64star.c</remarks>
    internal class Xoroshiro64SMutable
    {
        private readonly UInt32[] _s = new UInt32[2];
        
        /// <summary>
        /// Creates a new instance.
        /// </summary>
        /// <param name="seed">Seed value.</param>
        public Xoroshiro64SMutable(long seed)
        {
            var sm64 = new SplitMix64Struct(seed);
            for (var i = 0; i < 2; i++)
            {
                _s[i] = unchecked((UInt32)sm64.Next());
            }
        }
        
        public void SetSeed(long seed)
        {
            var sm64 = new SplitMix64Struct(seed);
            for (var i = 0; i < 2; i++)
            {
                _s[i] = unchecked((UInt32)sm64.Next());
            }
        }

        /// <summary>
        /// Returns the next 32-bit pseudo-random number.
        /// </summary>
        public int Next()
        {
            UInt32 s0 = _s[0];
            UInt32 s1 = _s[1];
            UInt32 result = unchecked(s0 * (UInt32)0x9E3779BB);

            s1 ^= s0;
            _s[0] = RotateLeft(s0, 26) ^ s1 ^ (s1 << 9);
            _s[1] = RotateLeft(s1, 13);

            return (int)result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static UInt32 RotateLeft(UInt32 x, int k)
        {
            return (x << k) | (x >> (32 - k));
        }
    }

    /// <summary>
    /// Seed initializer PRNG (splitmix64).
    /// </summary>
    /// <remarks>http://prng.di.unimi.it/splitmix64.c</remarks>
    internal struct SplitMix64Struct
    {
        private UInt64 _x;
        
        /// <summary>
        /// Creates a new instance.
        /// </summary>
        /// <param name="seed">Seed value.</param>
        public SplitMix64Struct(long seed)
        {
            _x = (UInt64)seed;
        }

        /// <summary>
        /// Returns the next 64-bit pseudo-random number.
        /// </summary>
        public long Next()
        {
            UInt64 z = unchecked(_x += 0x9e3779b97f4a7c15);
            z = unchecked((z ^ (z >> 30)) * 0xbf58476d1ce4e5b9);
            z = unchecked((z ^ (z >> 27)) * 0x94d049bb133111eb);
            return unchecked((Int64)(z ^ (z >> 31)));
        }
    }
}