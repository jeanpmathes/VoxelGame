// <copyright file="Decoding.hlsl" company="VoxelGame">
//     VoxelGame - a voxel-based video game.
//     Copyright (C) 2026 Jean Patrick Mathes
//      
//     This program is free software: you can redistribute it and/or modify
//     it under the terms of the GNU General Public License as published by
//     the Free Software Foundation, either version 3 of the License, or
//     (at your option) any later version.
//     
//     This program is distributed in the hope that it will be useful,
//     but WITHOUT ANY WARRANTY; without even the implied warranty of
//     MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
//     GNU General Public License for more details.
//     
//     You should have received a copy of the GNU General Public License
//     along with this program.  If not, see <https://www.gnu.org/licenses/>.
// </copyright>
// <author>jeanpmathes</author>

#ifndef VG_SHADER_DECODING_HLSL
#define VG_SHADER_DECODING_HLSL 

#define BITMASK(x) ( (1 << (x)) - 1 )

/**
 * Defines how to decode the data stored in the integer data passed along with the vertices.
 * Consider the wiki (https://github.com/jeanpmathes/VoxelGame/wiki/Section-Buffers) for more information.
 */
namespace vg
{
    namespace decode
    {
        /**
         * \brief Get the texture index.
         * \param data The data to decode.
         * \return The texture index.
         */
        uint GetTextureIndex(uint4 const data) { return data[0] & BITMASK(13); }

        /**
         * \brief Get the color of the tint.
         * \param data The data to decode.
         * \return The color of the tint.
         */
        float4 GetTintColor(uint4 const data)
        {
            uint r = (data[1] >> 28) & BITMASK(4);
            uint g = (data[1] >> 24) & BITMASK(4);
            uint b = (data[1] >> 20) & BITMASK(4);

            return float4(float3(r, g, b) / 15.0f, 1.0f);
        }

        /**
         * \brief Get the animation option.
         * \param data The data to decode.
         * \return Whether the quad is animated.
         */
        bool GetAnimationOption(uint4 const data) { return (data[1] >> 0) & BITMASK(1); }

        /**
         * \brief Get the texture rotation option.
         * \param data The data to decode.
         * \return Whether the quad texture is rotated.
         */
        bool GetTextureRotationOption(uint4 const data) { return (data[1] >> 1) & BITMASK(1); }

        /**
         * \brief Get the unshaded option.
         * \param data The data to decode.
         * \return Whether the quad is unshaded.
         */
        bool GetUnshadedOption(uint4 const data) { return (data[1] >> 2) & BITMASK(1); }

        /**
         * \brief Get the normal inverted option.
         * \param data The data to decode.
         * \return Whether the quad's normal is inverted.
         */
        bool GetNormalInvertedOption(uint4 const data) { return (data[1] >> 3) & BITMASK(1); }

        /**
         * \brief Decode a float4 from a base 17 number.
         * \param value The value to decode.
         * \return The decoded float4.
         */
        float4 DecodeFromBase17(uint const value)
        {
            uint x = value % 17;
            uint y = (value / 17) % 17;
            uint z = (value / 17 / 17) % 17;
            uint w = (value / 17 / 17 / 17) % 17;

            return float4(x, y, z, w) / 16.0f;
        }

        /**
         * \brief Get the UVs.
         * \param data The data to decode.
         * \return The UVs.
         */
        float4x2 GetUVs(uint4 const data)
        {
            float4 u = DecodeFromBase17((data[2] >> 15) & BITMASK(17));
            float4 v = DecodeFromBase17((data[3] >> 15) & BITMASK(17));

            float4x2 uvs;
            uvs[0] = float2(u.x, v.x);
            uvs[1] = float2(u.y, v.y);
            uvs[2] = float2(u.z, v.z);
            uvs[3] = float2(u.w, v.w);

            return uvs;
        }

        /**
         * \brief Get the texture repetition.
         * \param data The data to decode.
         * \return The texture repetition.
         */
        float2 GetTextureRepetition(uint4 const data)
        {
            uint const x = (data[2] >> 4) & BITMASK(4);
            uint const y = (data[2] >> 0) & BITMASK(4);

            return float2(x + 1, y + 1);
        }

        enum Foliage
        {
            IS_UPPER_PART   = 0,
            IS_DOUBLE_PLANT = 1,
        };

        /**
         * \brief Get the foliage option.
         * \param data The data to decode.
         * \param option The option to get.
         * \return True if the option is set to true.
         */
        bool GetFoliageOption(uint4 const data, Foliage const option) { return (data[2] >> option) & BITMASK(1); }
    }
}

#endif
