// Generates the Godot flavour of GameFramework's Variable classes.
//
// Upstream (UnityGameFramework.Runtime.Variable) provides one sealed class per
// supported value type: VarInt32, VarVector3, VarGameObject, ...
// The port needs the same shapes for the types Godot actually uses.
//
// usage: node tools/gen-variables.mjs
import { mkdir, writeFile } from 'node:fs/promises';
import { join } from 'node:path';

const outDir = join('src', 'GodotGameFramework', 'Variable');
await mkdir(outDir, { recursive: true });

// [className, C# type, human readable type description, extra using]
const types = [
  ['VarBoolean', 'bool', 'System.Boolean'],
  ['VarByte', 'byte', 'System.Byte'],
  ['VarByteArray', 'byte[]', 'System.Byte 数组'],
  ['VarChar', 'char', 'System.Char'],
  ['VarCharArray', 'char[]', 'System.Char 数组'],
  ['VarDateTime', 'DateTime', 'System.DateTime', 'using System;'],
  ['VarDecimal', 'decimal', 'System.Decimal'],
  ['VarDouble', 'double', 'System.Double'],
  ['VarInt16', 'short', 'System.Int16'],
  ['VarInt32', 'int', 'System.Int32'],
  ['VarInt64', 'long', 'System.Int64'],
  ['VarSByte', 'sbyte', 'System.SByte'],
  ['VarSingle', 'float', 'System.Single'],
  ['VarString', 'string', 'System.String'],
  ['VarUInt16', 'ushort', 'System.UInt16'],
  ['VarUInt32', 'uint', 'System.UInt32'],
  ['VarUInt64', 'ulong', 'System.UInt64'],

  ['VarVector2', 'Vector2', 'Godot.Vector2'],
  ['VarVector2I', 'Vector2I', 'Godot.Vector2I'],
  ['VarVector3', 'Vector3', 'Godot.Vector3'],
  ['VarVector3I', 'Vector3I', 'Godot.Vector3I'],
  ['VarVector4', 'Vector4', 'Godot.Vector4'],
  ['VarQuaternion', 'Quaternion', 'Godot.Quaternion'],
  ['VarColor', 'Color', 'Godot.Color'],
  ['VarRect2', 'Rect2', 'Godot.Rect2'],
  ['VarRect2I', 'Rect2I', 'Godot.Rect2I'],
  ['VarNodePath', 'NodePath', 'Godot.NodePath'],
  ['VarStringName', 'StringName', 'Godot.StringName'],
  ['VarVariant', 'Variant', 'Godot.Variant'],
  ['VarObject', 'GodotObject', 'Godot.GodotObject'],
  ['VarNode', 'Node', 'Godot.Node'],
  ['VarNode2D', 'Node2D', 'Godot.Node2D'],
  ['VarNode3D', 'Node3D', 'Godot.Node3D'],
  ['VarControl', 'Control', 'Godot.Control'],
  ['VarTexture2D', 'Texture2D', 'Godot.Texture2D'],
  ['VarMaterial', 'Material', 'Godot.Material'],
  ['VarAudioStream', 'AudioStream', 'Godot.AudioStream'],
  ['VarPackedScene', 'PackedScene', 'Godot.PackedScene'],
];

const banner = `//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------
`;

let generated = 0;
for (const [name, type, description, extraUsing] of types) {
  const extra = extraUsing ? `${extraUsing}\n` : '';
  const content = `${banner}
using GameFramework;
using Godot;
${extra}
namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// ${description} 变量类。
    /// </summary>
    public sealed class ${name} : Variable<${type}>
    {
        /// <summary>
        /// 初始化 ${description} 变量类的新实例。
        /// </summary>
        public ${name}()
        {
        }

        /// <summary>
        /// 从 ${description} 到 ${description} 变量类的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator ${name}(${type} value)
        {
            ${name} varValue = ReferencePool.Acquire<${name}>();
            varValue.Value = value;
            return varValue;
        }

        /// <summary>
        /// 从 ${description} 变量类到 ${description} 的隐式转换。
        /// </summary>
        /// <param name="value">值。</param>
        public static implicit operator ${type}(${name} value)
        {
            return value.Value;
        }
    }
}
`;

  await writeFile(join(outDir, `${name}.cs`), content, 'utf8');
  generated++;
}

console.log(`generated ${generated} variable classes into ${outDir}`);
