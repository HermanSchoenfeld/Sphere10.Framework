// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>What a radio's controller supports, as page 0 of its LMP feature mask lists it (Bluetooth Core, Vol 2, Part C, 3.3). The values
/// are the mask's bits; bits 20 to 22 hold the flow control lag, a number, and are left out.</summary>
[Flags]
public enum BluetoothLmpFeatures : ulong {
	/// <summary>No feature.</summary>
	None = 0,

	[Description("3-Slot Packets")]
	ThreeSlotPackets = 1UL << 0,

	[Description("5-Slot Packets")]
	FiveSlotPackets = 1UL << 1,

	[Description("Encryption")]
	Encryption = 1UL << 2,

	[Description("Slot Offset")]
	SlotOffset = 1UL << 3,

	[Description("Timing Accuracy")]
	TimingAccuracy = 1UL << 4,

	[Description("Role Switch")]
	RoleSwitch = 1UL << 5,

	[Description("Hold Mode")]
	HoldMode = 1UL << 6,

	[Description("Sniff Mode")]
	SniffMode = 1UL << 7,

	[Description("Park State")]
	ParkState = 1UL << 8,

	[Description("Power Control Requests")]
	PowerControlRequests = 1UL << 9,

	[Description("Channel Quality Driven Data Rate")]
	ChannelQualityDrivenDataRate = 1UL << 10,

	[Description("SCO Link")]
	ScoLink = 1UL << 11,

	[Description("HV2 Packets")]
	Hv2Packets = 1UL << 12,

	[Description("HV3 Packets")]
	Hv3Packets = 1UL << 13,

	[Description("µ-Law Log Synchronous Data")]
	MuLawLogSynchronousData = 1UL << 14,

	[Description("A-Law Log Synchronous Data")]
	ALawLogSynchronousData = 1UL << 15,

	[Description("CVSD Synchronous Data")]
	CvsdSynchronousData = 1UL << 16,

	[Description("Paging Parameter Negotiation")]
	PagingParameterNegotiation = 1UL << 17,

	[Description("Power Control")]
	PowerControl = 1UL << 18,

	[Description("Transparent Synchronous Data")]
	TransparentSynchronousData = 1UL << 19,

	[Description("Broadcast Encryption")]
	BroadcastEncryption = 1UL << 23,

	[Description("EDR ACL 2 Mb/s")]
	EnhancedDataRateAcl2Mbps = 1UL << 25,

	[Description("EDR ACL 3 Mb/s")]
	EnhancedDataRateAcl3Mbps = 1UL << 26,

	[Description("Enhanced Inquiry Scan")]
	EnhancedInquiryScan = 1UL << 27,

	[Description("Interlaced Inquiry Scan")]
	InterlacedInquiryScan = 1UL << 28,

	[Description("Interlaced Page Scan")]
	InterlacedPageScan = 1UL << 29,

	[Description("RSSI With Inquiry Results")]
	RssiWithInquiryResults = 1UL << 30,

	[Description("Extended SCO Link (EV3 Packets)")]
	ExtendedScoLink = 1UL << 31,

	[Description("EV4 Packets")]
	Ev4Packets = 1UL << 32,

	[Description("EV5 Packets")]
	Ev5Packets = 1UL << 33,

	[Description("AFH Capable Peripheral")]
	AfhCapablePeripheral = 1UL << 35,

	[Description("AFH Classification Peripheral")]
	AfhClassificationPeripheral = 1UL << 36,

	[Description("BR/EDR Not Supported")]
	BrEdrNotSupported = 1UL << 37,

	[Description("LE Supported (Controller)")]
	LowEnergySupported = 1UL << 38,

	[Description("3-Slot EDR ACL Packets")]
	ThreeSlotEnhancedDataRateAclPackets = 1UL << 39,

	[Description("5-Slot EDR ACL Packets")]
	FiveSlotEnhancedDataRateAclPackets = 1UL << 40,

	[Description("Sniff Subrating")]
	SniffSubrating = 1UL << 41,

	[Description("Pause Encryption")]
	PauseEncryption = 1UL << 42,

	[Description("AFH Capable Central")]
	AfhCapableCentral = 1UL << 43,

	[Description("AFH Classification Central")]
	AfhClassificationCentral = 1UL << 44,

	[Description("EDR eSCO 2 Mb/s")]
	EnhancedDataRateEsco2Mbps = 1UL << 45,

	[Description("EDR eSCO 3 Mb/s")]
	EnhancedDataRateEsco3Mbps = 1UL << 46,

	[Description("3-Slot EDR eSCO Packets")]
	ThreeSlotEnhancedDataRateEscoPackets = 1UL << 47,

	[Description("Extended Inquiry Response")]
	ExtendedInquiryResponse = 1UL << 48,

	[Description("Simultaneous LE And BR/EDR (Controller)")]
	SimultaneousLowEnergyAndBrEdr = 1UL << 49,

	[Description("Secure Simple Pairing (Controller)")]
	SecureSimplePairing = 1UL << 51,

	[Description("Encapsulated PDU")]
	EncapsulatedPdu = 1UL << 52,

	[Description("Erroneous Data Reporting")]
	ErroneousDataReporting = 1UL << 53,

	[Description("Non-Flushable Packet Boundary Flag")]
	NonFlushablePacketBoundaryFlag = 1UL << 54,

	[Description("Link Supervision Timeout Changed Event")]
	LinkSupervisionTimeoutChangedEvent = 1UL << 56,

	[Description("Variable Inquiry TX Power Level")]
	VariableInquiryTxPowerLevel = 1UL << 57,

	[Description("Enhanced Power Control")]
	EnhancedPowerControl = 1UL << 58,

	[Description("Extended Features")]
	ExtendedFeatures = 1UL << 63
}
