// MonoGame - Copyright (C) MonoGame Foundation, Inc
// This file is subject to the terms and conditions defined in
// file 'LICENSE.txt', which is part of this source code package.

using System;
using Microsoft.Xna.Framework.Graphics;

namespace MonoGame.OpenGL
{
    internal class GraphicsContext : IGraphicsContext, IDisposable
    {
        private IntPtr _context;
        private IntPtr _winHandle;
        private bool _disposed;

        public int SwapInterval
        {
            get
            {
                return Sdl.GL.GetSwapInterval();
            }
            set
            {
                Sdl.GL.SetSwapInterval(value);
            }
        }

        public bool IsDisposed
        {
            get { return _disposed; }
        }

		public bool IsCurrent
		{
			get { return true; }
		}

        /// <summary>
        /// School Rush: ask for OpenGL 3.2 core first. Set SCHOOLRUSH_GL=2.1 to go straight to the old context, for a driver
        /// that says yes to 3.2 and then draws nothing.
        /// </summary>
        internal static bool WantsCoreProfile = Environment.GetEnvironmentVariable("SCHOOLRUSH_GL") != "2.1";

        internal static void RequestVersion(bool core)
        {
            const int forwardCompatible = 2, coreProfile = 1;
            Sdl.GL.SetAttribute(Sdl.GL.Attribute.ContextMajorVersion, core ? 3 : 2);
            Sdl.GL.SetAttribute(Sdl.GL.Attribute.ContextMinorVersion, core ? 2 : 1);
            // macOS has 3.2 only as a forward compatible core profile.
            Sdl.GL.SetAttribute(Sdl.GL.Attribute.ContextFlags, core ? forwardCompatible : 0);
            Sdl.GL.SetAttribute(Sdl.GL.Attribute.ContextProfileMAsl, core ? coreProfile : 0);
        }

        public GraphicsContext(IWindowInfo info)
        {
            if (_disposed)
                return;
            
            SetWindowHandle(info);
            _context = Sdl.GL.CreateContext(_winHandle);
            if (_context == IntPtr.Zero && WantsCoreProfile)
            {
                WantsCoreProfile = false;
                RequestVersion(core: false);
                _context = Sdl.GL.CreateContext(_winHandle);
            }

            // GL entry points must be loaded after the GL context creation, otherwise some Windows drivers will return only GL 1.3 compatible functions
            try
            {
                OpenGL.GL.LoadEntryPoints();
            }
            catch (EntryPointNotFoundException)
            {
                throw new PlatformNotSupportedException(
                    "MonoGame requires OpenGL 3.0 compatible drivers, or either ARB_framebuffer_object or EXT_framebuffer_object extensions. " +
                    "Try updating your graphics drivers.");
            }
        }

        public void MakeCurrent(IWindowInfo info)
        {
            if (_disposed)
                return;
            
            SetWindowHandle(info);
            Sdl.GL.MakeCurrent(_winHandle, _context);
        }

        public void SwapBuffers()
        {
            if (_disposed)
                return;
            
            Sdl.GL.SwapWindow(_winHandle);
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            GraphicsDevice.DisposeContext(_context);
            _context = IntPtr.Zero;
            _disposed = true;
        }

        internal void DisposeImmediately()
        {
            if (_disposed)
                return;

            Sdl.GL.MakeCurrent(_winHandle, IntPtr.Zero);
            Sdl.GL.DeleteContext(_context);
            _context = IntPtr.Zero;
            _disposed = true;
        }

        private void SetWindowHandle(IWindowInfo info)
        {
            if (info == null)
                _winHandle = IntPtr.Zero;
            else
                _winHandle = info.Handle;
        }
    }
}
