// (c) Meta Platforms, Inc. and affiliates. Confidential and proprietary.
/*
 * This file was @generated with arvr/projects/horizon-platform-sdk/tools/codegen. Do not modify it!
 * To regenerate this file, run: `buck run //arvr/projects/horizon-platform-sdk/tools/codegen:cli - - -all -g "Unity, CSharp"`
 * @generated SignedSource<<61f2a2848544a64fc52cc964f98c0fef>>
 */

namespace Oculus.Platform
{

    using Description = System.ComponentModel.DescriptionAttribute;
    using UnityEngine.Scripting;

    /// Enum for how long a notification toast stays on screen before it is
    /// dismissed automatically. A duration other than
    /// NotificationDisplayDuration.Default is granted per notification type, so a
    /// request for a longer duration is honored only for apps the platform has
    /// approved for it and otherwise falls back to DEFAULT.
    [Preserve]
    public enum NotificationDisplayDuration : int
    {
        /// The standard duration, five seconds.
        [Description("DEFAULT")]
        [Preserve]
        Default,

        /// An extended duration of fifteen seconds, for notifications the user is
        /// expected to read and act on, such as a reminder for an event that is about
        /// to start.
        [Description("EXTENDED")]
        [Preserve]
        Extended,

        
    }

}
