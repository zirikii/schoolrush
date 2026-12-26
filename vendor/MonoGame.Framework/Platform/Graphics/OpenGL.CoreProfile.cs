// School Rush addition to MonoGame: what an OpenGL 3.2 core profile context needs that a 2.1 context does not.

using System;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework.Graphics;

namespace MonoGame.OpenGL
{
    partial class GL
    {
        private const int NumExtensions = 0x821D;
        private const int ContextProfileMask = 0x9126;
        private const int CoreProfileBit = 1;

        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        private delegate IntPtr GetStringiDelegate(StringName name, uint index);
        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        private delegate void GenVertexArraysDelegate(int count, out int array);
        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        private delegate void BindVertexArrayDelegate(int array);

        private static GetStringiDelegate _getStringi;

        /// <summary>Whether the context that is open now is a core profile one, which has no client-side arrays and no old GLSL.</summary>
        internal static bool IsCoreProfile { get; private set; }

        private static void LoadCoreProfile()
        {
            IsCoreProfile = false;
            Extensions = null;
            var version = GetString(StringName.Version);
            if (string.IsNullOrEmpty(version) || version[0] < '3') return;

            GetInteger((GetPName)ContextProfileMask, out var profile);
            // 3.0 and 3.1 don't know the question, and are not core.
            if (GetError() != ErrorCode.NoError || (profile & CoreProfileBit) == 0) return;

            _getStringi = LoadFunction<GetStringiDelegate>("glGetStringi", true);
            // A core profile draws nothing without a vertex array object. MonoGame keeps track of attributes itself, so one is enough.
            LoadFunction<GenVertexArraysDelegate>("glGenVertexArrays", true)(1, out var array);
            LoadFunction<BindVertexArrayDelegate>("glBindVertexArray", true)(array);
            IsCoreProfile = true;
        }

        private static void AddCoreExtensions()
        {
            GetInteger((GetPName)NumExtensions, out var count);
            for (var i = 0; i < count; i++) Extensions.Add(Marshal.PtrToStringAnsi(_getStringi(StringName.Extensions, (uint)i)));
        }

        /// <summary>
        /// Turns the GLSL 1.10 in a compiled effect into GLSL 1.50. Text that states its own version is left as it is. The
        /// outputs of a pixel shader become one array, because an array always starts at the first render target.
        /// </summary>
        internal static string ModernizeShader(string glsl, bool isVertex)
        {
            if (!IsCoreProfile || glsl.TrimStart().StartsWith("#version", StringComparison.Ordinal)) return glsl;
            glsl = Regex.Replace(glsl, @"\battribute\b", "in");
            glsl = Regex.Replace(glsl, @"\bvarying\b", isVertex ? "out" : "in");
            glsl = Regex.Replace(glsl, @"\btexture(2D|3D|Cube)(Lod|Proj)?\b", "texture$2");
            if (isVertex) return "#version 150\n" + glsl;

            glsl = Regex.Replace(glsl, @"\bgl_FragColor\b", "mg_FragData[0]").Replace("gl_FragData[", "mg_FragData[", StringComparison.Ordinal);
            var outputs = 1;
            foreach (Match match in Regex.Matches(glsl, @"mg_FragData\[(\d)\]")) outputs = Math.Max(outputs, match.Groups[1].Value[0] - '0' + 1);
            return $"#version 150\nout vec4 mg_FragData[{outputs}];\n" + glsl;
        }
    }
}

namespace Microsoft.Xna.Framework.Graphics
{
    public partial class GraphicsDevice
    {
        private int _streamVertices, _streamIndices;

        /// <summary>School Rush: the OpenGL version, renderer and profile in words, for reports.</summary>
        public string DriverDescription =>
            $"{MonoGame.OpenGL.GL.GetString(MonoGame.OpenGL.StringName.Version)} / {MonoGame.OpenGL.GL.GetString(MonoGame.OpenGL.StringName.Renderer)} / {(IsCoreProfile ? "3.2 core" : "2.1")}";

        /// <summary>School Rush: whether shaders written for GLSL 1.50 can run.</summary>
        public bool IsCoreProfile => MonoGame.OpenGL.GL.IsCoreProfile;

        /// <summary>School Rush: waits until everything drawn so far is done, for timing.</summary>
        public void FinishDrawing() => MonoGame.OpenGL.GL.Finish();

        /// <summary>
        /// A core profile can't draw from an array in memory, so it goes into a buffer first. Returns where in the buffer the
        /// data starts, which takes the place of the array's address.
        /// </summary>
        private void StreamToBuffer(MonoGame.OpenGL.BufferTarget target, ref int buffer, IntPtr data, int bytes)
        {
            if (buffer == 0) MonoGame.OpenGL.GL.GenBuffers(1, out buffer);
            MonoGame.OpenGL.GL.BindBuffer(target, buffer);
            MonoGame.OpenGL.GL.BufferData(target, (IntPtr)bytes, data, MonoGame.OpenGL.BufferUsageHint.StreamDraw);
            GraphicsExtensions.CheckGLError();
        }
    }
}
