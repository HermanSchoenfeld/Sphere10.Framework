// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

[Obsolete("Use MeetingNotesBlock instead. The 'transcription' block type was renamed to 'meeting_notes' in Notion API version 2026-03-11.")]
public class TranscriptionBlock : Block {
#pragma warning disable CS0618
	public override BlockType Type => BlockType.Transcription;
#pragma warning restore CS0618

	[JsonProperty("transcription")]
	public TranscriptionBlockResponse Transcription { get; set; }
}

public class TranscriptionBlockResponse {
	[JsonProperty("title")]
	public IEnumerable<RichTextBase> Title { get; set; }

	[JsonProperty("status")]
	public string Status { get; set; }

	[JsonProperty("children")]
	public TranscriptionChildrenResponse Children { get; set; }

	[JsonProperty("calendar_event")]
	public TranscriptionCalendarEventResponse CalendarEvent { get; set; }

	[JsonProperty("recording")]
	public TranscriptionRecordingResponse Recording { get; set; }
}

public class TranscriptionChildrenResponse {
	[JsonProperty("summary_block_id")]
	public string SummaryBlockId { get; set; }

	[JsonProperty("notes_block_id")]
	public string NotesBlockId { get; set; }

	[JsonProperty("transcript_block_id")]
	public string TranscriptBlockId { get; set; }
}

public class TranscriptionCalendarEventResponse {
	[JsonProperty("start_time")]
	public string StartTime { get; set; }

	[JsonProperty("end_time")]
	public string EndTime { get; set; }

	[JsonProperty("attendees")]
	public IEnumerable<string> Attendees { get; set; }
}

public class TranscriptionRecordingResponse {
	[JsonProperty("start_time")]
	public string StartTime { get; set; }

	[JsonProperty("end_time")]
	public string EndTime { get; set; }
}
