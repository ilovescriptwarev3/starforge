// (c) Meta Platforms, Inc. and affiliates. Confidential and proprietary.
/*
 * This file was @generated with arvr/projects/horizon-platform-sdk/tools/codegen. Do not modify it!
 * To regenerate this file, run: `buck run //arvr/projects/horizon-platform-sdk/tools/codegen:cli - - -all -g "Unity, CSharp"`
 * @generated SignedSource<<d80c15bbf282ba56d8e9d0084a26f17d>>
 */

namespace Oculus.Platform.Models
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using UnityEngine;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Converters;
    using UnityEngine.Scripting;

    /// A UserAccountAgeCategory represents the age category of a Meta user. This
    /// object contains information about the user's age group, which can be used
    /// for various purposes such as targeted advertising or content restriction.
    /// The possible values for the age category are defined in the
    /// AccountAgeCategory.
    [Preserve]
    public class UserAccountAgeCategory
    {
        /// Age category of the user in Meta account. This field represents the age
        /// group that the user falls into, and the possible values for this field are
        /// defined in the AccountAgeCategory.
        [JsonProperty("age_category")]
        [JsonConverter(typeof(EnumDescriptionConverter<AccountAgeCategory>))]
        [Preserve]
        public AccountAgeCategory AgeCategory { get; set; }
        /// Detailed age category of the user in Meta account, which splits teenagers
        /// into early teens (13-15) and late teens (16-17), or the applicable ages in
        /// the user's region. The possible values for this field are defined in the
        /// DetailedAgeCategory.Unknown on Horizon OS versions earlier than v210.
        [JsonProperty("detailed_age_category")]
        [JsonConverter(typeof(EnumDescriptionConverter<DetailedAgeCategory>))]
        [Preserve]
        public DetailedAgeCategory DetailedAgeCategory { get; set; }
        
        public string ToJson()
        {
            return JsonConvert.SerializeObject(this, Formatting.Indented);
        }
    }
    
}
