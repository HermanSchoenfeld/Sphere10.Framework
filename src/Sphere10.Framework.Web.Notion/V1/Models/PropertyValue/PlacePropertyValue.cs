// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class PlacePropertyValue : PropertyValue {
	public override PropertyValueType Type => PropertyValueType.Place;

	[JsonProperty("place")]
	public PlaceInfo Place { get; set; }

	public class PlaceInfo {
		[JsonProperty("lat")]
		public double Lat { get; set; }

		[JsonProperty("lon")]
		public double Lon { get; set; }

		[JsonProperty("name")]
		public string Name { get; set; }

		[JsonProperty("address")]
		public string Address { get; set; }

		[JsonProperty("aws_place_id")]
		public string AwsPlaceId { get; set; }

		[JsonProperty("google_place_id")]
		public string GooglePlaceId { get; set; }
	}
}
