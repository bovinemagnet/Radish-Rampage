using Unity.Mathematics;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>
    /// Decides what each finger is doing: one half moves, the buttons jump, slide, thump and dig, and the rest
    /// of the other half turns the camera, or pinches to zoom. A finger keeps the job it started with. Positions are pixels.
    /// </summary>
    public sealed class TouchZones
    {
        private const int NoFinger = -1;
        // A tap that slides further than this share of the screen height is a drag.
        private const float TapSlide = 0.04f;

        public float2 ScreenSize;
        /// <summary>For left-handers, with the buttons on the left.</summary>
        public bool StickOnRight;
        public float StickRadius;
        public float2 ButtonCentre;
        public float ButtonRadius;
        public float2 ThumpCentre;
        /// <summary>0 when this scene has no Thump button.</summary>
        public float ThumpRadius;
        /// <summary>Where a tap pauses. Empty when this scene has no clock.</summary>
        public Rect ClockArea;

        private int _stickFinger = NoFinger;
        private int _lookFinger = NoFinger;
        private int _pinchFinger = NoFinger;
        private int _buttonFinger = NoFinger;
        private int _pawFinger = NoFinger;
        private int _clockFinger = NoFinger;
        private float2 _clockFrom;
        private float2 _lookFrom;
        private float2 _pinchFrom;
        private float _pinch = 1f;
        private float2 _look;
        private bool _tappedSinceRead;
        private bool _thumpedSinceRead;
        private bool _clockTapped;

        public float2 StickBase { get; private set; }
        /// <summary>How far the stick is pushed, at most 1 long.</summary>
        public float2 Stick { get; private set; }
        public bool StickActive => _stickFinger != NoFinger;
        public bool ButtonHeld => _buttonFinger != NoFinger;
        public bool PawHeld => _pawFinger != NoFinger;

        public bool IsStickSide(float2 position) => position.x < ScreenSize.x * 0.5f != StickOnRight;

        /// <param name="resting">True for a finger that was down already, which cannot tap the clock.</param>
        public void Began(int finger, float2 position, bool resting = false)
        {
            if (!resting && ClockArea.Contains(position))
            {
                _clockFinger = finger;
                _clockFrom = position;
            }
            else if (!ButtonHeld && math.distance(position, ButtonCentre) <= ButtonRadius)
            {
                _buttonFinger = finger;
                _tappedSinceRead = true;
            }
            else if (!PawHeld && math.distance(position, ThumpCentre) <= ThumpRadius)
            {
                _pawFinger = finger;
                _thumpedSinceRead = true;
            }
            else if (IsStickSide(position))
            {
                if (StickActive) return;
                _stickFinger = finger;
                StickBase = position;
                Stick = float2.zero;
            }
            else if (_lookFinger == NoFinger)
            {
                _lookFinger = finger;
                _lookFrom = position;
            }
            else if (_pinchFinger == NoFinger)
            {
                _pinchFinger = finger;
                _pinchFrom = position;
            }
        }

        public void Moved(int finger, float2 position)
        {
            if (finger == _clockFinger)
            {
                if (math.distance(position, _clockFrom) <= ScreenSize.y * TapSlide) return;
                _clockFinger = NoFinger;
                Began(finger, position, true);
            }
            else if (finger == _stickFinger)
            {
                float2 offset = position - StickBase;
                float distance = math.length(offset);
                if (distance > StickRadius)
                {
                    StickBase = position - offset / distance * StickRadius;
                    offset = position - StickBase;
                }
                Stick = offset / StickRadius;
            }
            else if (finger == _lookFinger || finger == _pinchFinger)
            {
                float apart = FingersApart;
                if (finger == _pinchFinger) _pinchFrom = position;
                else
                {
                    if (_pinchFinger == NoFinger) _look += position - _lookFrom;
                    _lookFrom = position;
                }
                if (_pinchFinger != NoFinger) _pinch *= FingersApart / apart;
            }
        }

        public void Ended(int finger)
        {
            if (finger == _stickFinger)
            {
                _stickFinger = NoFinger;
                Stick = float2.zero;
            }
            else if (finger == _pinchFinger) _pinchFinger = NoFinger;
            else if (finger == _lookFinger)
            {
                // The other half of a pinch goes on to turn the camera, from where it is.
                (_lookFinger, _lookFrom) = (_pinchFinger, _pinchFrom);
                _pinchFinger = NoFinger;
            }
            else if (finger == _buttonFinger) _buttonFinger = NoFinger;
            else if (finger == _pawFinger) _pawFinger = NoFinger;
            else if (finger == _clockFinger)
            {
                _clockFinger = NoFinger;
                _clockTapped = true;
            }
        }

        public void ReleaseAll()
        {
            _stickFinger = _lookFinger = _pinchFinger = _buttonFinger = _pawFinger = _clockFinger = NoFinger;
            Stick = float2.zero;
            _look = float2.zero;
            _pinch = 1f;
            _tappedSinceRead = _thumpedSinceRead = _clockTapped = false;
        }

        /// <summary>Camera drag in pixels since the last call.</summary>
        public float2 TakeLook()
        {
            float2 look = _look;
            _look = float2.zero;
            return look;
        }

        /// <summary>How many times further apart two fingers are than at the last call. 1 without a pinch.</summary>
        public float TakePinch()
        {
            float pinch = _pinch;
            _pinch = 1f;
            return pinch;
        }

        // Never 0, for two fingers that land in the same place.
        private float FingersApart => math.max(math.distance(_lookFrom, _pinchFrom), 1f);

        /// <summary>True once after a finger has tapped the clock.</summary>
        public bool TakeClockTap()
        {
            bool tapped = _clockTapped;
            _clockTapped = false;
            return tapped;
        }

        /// <summary>As <see cref="TakeButton"/>, for the paw that thumps and digs.</summary>
        public bool TakePaw()
        {
            bool down = PawHeld || _thumpedSinceRead;
            _thumpedSinceRead = false;
            return down;
        }

        /// <summary>True while held, and once for a tap that began and ended between two calls.</summary>
        public bool TakeButton()
        {
            bool down = ButtonHeld || _tappedSinceRead;
            _tappedSinceRead = false;
            return down;
        }
    }
}
