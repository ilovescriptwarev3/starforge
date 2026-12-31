// (c) Meta Platforms, Inc. and affiliates. Confidential and proprietary.
/*
 * This file was @generated with arvr/projects/horizon-platform-sdk/tools/codegen. Do not modify it!
 * To regenerate this file, run: `buck run //arvr/projects/horizon-platform-sdk/tools/codegen:cli - - -all -g "Unity, CSharp"`
 * @generated SignedSource<<1b66358303e80b244b9a74a0fee75392>>
 */

namespace Oculus.Platform
{

    using Description = System.ComponentModel.DescriptionAttribute;
    using UnityEngine.Scripting;

    /// The detailed age category in a Meta account splits teenagers into early and
    /// late teens, so apps can apply age-appropriate experiences within the teen
    /// range. The values are used in UserAccountAgeCategory.DetailedAgeCategory.
    /// See more details
    /// [here](https://developer.oculus.com/documentation/android-apps/ps-get-age-category-api).
    [Preserve]
    public enum DetailedAgeCategory : int
    {
        /// Represents that the DetailedAgeCategory is unknown.
        [Description("UNKNOWN")]
        [Preserve]
        Unknown,

        /// Child age group for users between the ages of 10-12 (or applicable age in
        /// user's region).
        [Description("CHILD")]
        [Preserve]
        Child,

        /// Early teen age group for users between the ages of 13-15 (or applicable age
        /// in user's region).
        [Description("EARLY_TEEN")]
        [Preserve]
        EarlyTeen,

        /// Late teen age group for users between the ages of 16-17 (or applicable age
        /// in user's region).
        [Description("LATE_TEEN")]
        [Preserve]
        LateTeen,

        /// Adult age group for users ages 18 and up (or applicable age in user's
        /// region).
        [Description("ADULT")]
        [Preserve]
        Adult,

        
    }

}
