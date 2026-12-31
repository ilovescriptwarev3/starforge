// (c) Meta Platforms, Inc. and affiliates. Confidential and proprietary.
/*
 * This file was @generated with arvr/projects/horizon-platform-sdk/tools/codegen. Do not modify it!
 * To regenerate this file, run: `buck run //arvr/projects/horizon-platform-sdk/tools/codegen:cli - - -all -g "Unity, CSharp"`
 * @generated SignedSource<<ae23d87a9ccfc4bdfc5488cfba63cdfc>>
 */

using UnityEngine;
using Newtonsoft.Json;
using Oculus.Platform.Models;
using System;
using System.Collections.Generic;

namespace Oculus.Platform
{
    /// The RateAndReview APIs proviide methods for rating and review related
    /// operations, including soliciting rating and checking the eligibility of
    /// soliciting rating
    public static partial class RateAndReview
    {
        /// Check the eligibility to launch UI for soliciting ratings and review for
        /// current app and user. This method returns an accurate result only for a
        /// limited set of approved apps. Other apps may receive a `false` result
        /// regardless of actual eligibility. Do not use this method to decide whether
        /// to call rate_and_review_launcher(). Call rate_and_review_launcher()
        /// directly and handle status code 1002 (PROVIDER_FEATURE_NOT_ENABLED) if
        /// launch is not allowed.
        public static Request<ApplicationCanViewerRateAndReview> CanLaunchRateAndReview()
        {
            if (Core.IsInitialized())
            {
                  var request = new Dictionary<string, object>
                {
                };

                var settings = new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Ignore
                };
                string jsonRequest = JsonConvert.SerializeObject(request, settings);

                ulong requestHandle = PlatformClient.MakeRequest("rate_and_review", "can_launch_rate_and_review", 1, jsonRequest, 0);
                return new Request<ApplicationCanViewerRateAndReview>(requestHandle);
            }

            Debug.LogError(Core.PlatformUninitializedError);
            return null;
        }

        /// Launch UI for soliciting rating and review
        public static Request RateAndReviewLauncher()
        {
            if (Core.IsInitialized())
            {
                  var request = new Dictionary<string, object>
                {
                };

                var settings = new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Ignore
                };
                string jsonRequest = JsonConvert.SerializeObject(request, settings);

                ulong requestHandle = PlatformClient.MakeRequest("rate_and_review", "rate_and_review_launcher", 1, jsonRequest, 0);
                return new Request(requestHandle);
            }

            Debug.LogError(Core.PlatformUninitializedError);
            return null;
        }

        
    }
}
