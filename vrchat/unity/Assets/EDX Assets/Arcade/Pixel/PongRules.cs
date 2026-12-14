// EDX Terminal Arcade for VRChat, by Maddie/Matta (E_DX). MIT licence: see LICENSE.md in the package.
// Pong rules for UdonSharp, kept free of Unity so CI tests them. The court is Width x Height pixels; the paddles
// sit at x = PaddleX (player) and Width - 1 - PaddleX (computer), Paddle pixels tall. Positions are floats.

namespace RBI.Arcade
{
    public static class PongRules
    {
        public const float Width = 64f, Height = 52f, Paddle = 10f, PaddleX = 3f, Ball = 2f;

        /// Where the ball leaves a paddle: the further from the paddle's middle it hits, the steeper it goes.
        /// Returns the new vertical speed for a ball travelling at speed.
        public static float Deflect(float ballY, float paddleTop, float speed)
        {
            float centre = paddleTop + Paddle / 2f;
            float offset = (ballY + Ball / 2f - centre) / (Paddle / 2f);   // -1 (top) to 1 (bottom)
            if (offset < -1f) offset = -1f;
            if (offset > 1f) offset = 1f;
            return offset * speed * 0.75f;
        }

        /// Whether a ball at (x, y) overlaps a paddle whose top is at paddleTop and whose face is at column px.
        public static bool HitsPaddle(float x, float y, float px, float paddleTop)
        {
            return x <= px + 1f && x + Ball >= px && y + Ball >= paddleTop && y <= paddleTop + Paddle;
        }

        /// Bounces off the top and bottom walls: returns the new y and flips vy (through the ref) if it hit one.
        public static float BounceWalls(float y, ref float vy)
        {
            if (y < 0f) { vy = -vy; return -y; }
            float bottom = Height - Ball;
            if (y > bottom) { vy = -vy; return bottom - (y - bottom); }
            return y;
        }

        /// The computer's paddle: follows the ball at up to maxStep a frame, only while the ball comes its way.
        public static float ComputerMove(float paddleTop, float ballY, float ballVx, float maxStep)
        {
            float target = ballVx > 0f ? ballY + Ball / 2f - Paddle / 2f : Height / 2f - Paddle / 2f;
            float step = target - paddleTop;
            if (step > maxStep) step = maxStep;
            if (step < -maxStep) step = -maxStep;
            return ClampPaddle(paddleTop + step);
        }

        public static float ClampPaddle(float top)
        {
            return top < 0f ? 0f : (top > Height - Paddle ? Height - Paddle : top);
        }
    }
}
