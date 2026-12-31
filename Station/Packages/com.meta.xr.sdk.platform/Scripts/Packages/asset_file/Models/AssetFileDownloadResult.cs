// (c) Meta Platforms, Inc. and affiliates. Confidential and proprietary.
/*
 * This file was @generated with arvr/projects/horizon-platform-sdk/tools/codegen. Do not modify it!
 * To regenerate this file, run: `buck run //arvr/projects/horizon-platform-sdk/tools/codegen:cli - - -all -g "Unity, CSharp"`
 * @generated SignedSource<<870b076200e53b345d3e82abd49d0272>>
 */

#pragma warning disable 0618

namespace Oculus.Platform.Models
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using UnityEngine;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Converters;
    using UnityEngine.Scripting;

    /// An AssetFileDownloadResult represents an asset that has been successfully
    /// downloaded. It's used to store information about an asset that has been
    /// downloaded, such as its location on the local file system and its unique
    /// identifier asset file ID. It can be retrieved using
    /// AssetFile.DownloadByName.
    [Preserve]
    public class AssetFileDownloadResult
    {
        /// ID of the asset file. It can be retrieved using AssetDetails.Asset_id). It
        /// can be used to retrieve the AssetFileDownloadResult by @internal_link.
        [JsonProperty("asset_id")]
        [JsonConverter(typeof(UInt64EmptyStringConverter))]
        [Preserve]
        public UInt64 AssetId { get; set; }
        /// File path of the asset file.
        [JsonProperty("filepath")]
        [Preserve]
        public string Filepath { get; set; }
        /// The name of the asset file. This is the value to pass to the by-name APIs,
        /// such as AssetFile.DownloadByName, to reference this asset file.
        [JsonProperty("name")]
        [Preserve]
        public string Name { get; set; }
        
        public string ToJson()
        {
            return JsonConvert.SerializeObject(this, Formatting.Indented);
        }
    }
    
}
