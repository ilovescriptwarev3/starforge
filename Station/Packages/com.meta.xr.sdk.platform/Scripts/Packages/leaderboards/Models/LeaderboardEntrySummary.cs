// (c) Meta Platforms, Inc. and affiliates. Confidential and proprietary.
/*
 * This file was @generated with arvr/projects/horizon-platform-sdk/tools/codegen. Do not modify it!
 * To regenerate this file, run: `buck run //arvr/projects/horizon-platform-sdk/tools/codegen:cli - - -all -g "Unity, CSharp"`
 * @generated SignedSource<<a82e0ba5fa48f1e4a58aab33347e1c34>>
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

    /// Leaderboard-wide values reported alongside a page of LeaderboardEntry
    /// results. Each field is absent when the server did not report it.
    [Preserve]
    public class LeaderboardEntrySummary
    {
        /// The score at the losing end of the leaderboard: the lowest score, or the
        /// highest score on a leaderboard where lower scores rank higher. The server
        /// caches it, so it can lag score changes to existing entries. Absent whenever
        /// the server did not report it, including when the headset OS, or on PC the
        /// Link runtime, predates this field, when the leaderboard is empty, and when
        /// the request filters entries (for example to friends or to specific user
        /// IDs).
        [JsonProperty("worst_score")]
        [JsonConverter(typeof(LenientNullableInt64Converter))]
        [Preserve]
        public long? WorstScore { get; set; }
        
        public string ToJson()
        {
            return JsonConvert.SerializeObject(this, Formatting.Indented);
        }
    }
    
}
