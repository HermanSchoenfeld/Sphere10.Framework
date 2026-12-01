// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Sphere10.Framework;
using Sphere10.Framework.Windows;
using Sphere10.Framework.Windows.Bluetooth;

namespace Tools;

public static partial class Windows {

	public static partial class Bluetooth {
		private const int ErrorCancelled = 1223;

		/// <summary>
		/// Pairs with a device. Windows asks once for the pairing to be confirmed, and <paramref name="answer"/> gives the user's answer: whether
		/// the numbers match, a PIN or a passkey. Answers true when the device is paired, including a device that already was, and false when the
		/// user or the device refused.
		/// </summary>
		/// <param name="device">The device, as a search or the remembered devices listed it.</param>
		/// <param name="answer">Asks the user. It runs on a worker while Windows waits, and its token is cancelled with the pairing's.</param>
		/// <param name="cancellationToken">Cancelling while the user is asked refuses the pairing; Windows' own wait cannot be interrupted.</param>
		/// <exception cref="Win32Exception">Windows could not pair, such as a device out of range.</exception>
		public static Task<bool> PairAsync(WindowsBluetoothDevice device,
			Func<WindowsBluetoothPairingRequest, CancellationToken, Task<WindowsBluetoothPairingAnswer>> answer, CancellationToken cancellationToken = default) {
			Guard.ArgumentNotNull(device, nameof(device));
			Guard.ArgumentNotNull(answer, nameof(answer));
			return Task.Run(() => Pair(device, answer, cancellationToken), cancellationToken);
		}

		/// <summary>Builds the BLUETOOTH_AUTHENTICATE_RESPONSE that answers a request.</summary>
		/// <exception cref="ArgumentException">The answer lacks what the method needs, such as a PIN of 1 to 16 bytes.</exception>
		internal static byte[] BuildPairingResponse(BluetoothAddress address, WindowsBluetoothPairingRequest request, WindowsBluetoothPairingAnswer answer) {
			// The address and the method identify what is answered; a refusal is the negative flag alone.
			var response = new byte[WinAPI.BTHPROPS.BLUETOOTH_AUTHENTICATE_RESPONSE_SIZE];
			EndianBitConverter.Little.GetBytes(address.Value).CopyTo(response, 0);
			EndianBitConverter.Little.GetBytes((int)request.Method).CopyTo(response, WinAPI.BTHPROPS.BLUETOOTH_AUTHENTICATE_RESPONSE_METHOD_OFFSET);
			if (!answer.Accepted) {
				response[WinAPI.BTHPROPS.BLUETOOTH_AUTHENTICATE_RESPONSE_NEGATIVE_OFFSET] = 1;
				return response;
			}

			// A PIN is its bytes and their count, a passkey or number one 32-bit value.
			var union = WinAPI.BTHPROPS.BLUETOOTH_AUTHENTICATE_RESPONSE_UNION_OFFSET;
			switch (request.Method) {
				case BluetoothPairingMethod.Legacy:
					var pin = Encoding.UTF8.GetBytes(answer.Pin ?? string.Empty);
					Guard.Argument(pin.Length is > 0 and <= WindowsBluetoothPairingAnswer.MaximumPinBytes, nameof(answer), "A PIN has 1 to 16 bytes.");
					pin.CopyTo(response, union);
					response[WinAPI.BTHPROPS.BLUETOOTH_AUTHENTICATE_RESPONSE_PIN_LENGTH_OFFSET] = (byte)pin.Length;
					break;
				case BluetoothPairingMethod.Passkey:
					Guard.Argument(answer.Passkey is <= WindowsBluetoothPairingAnswer.MaximumPasskey, nameof(answer), "A passkey has six digits.");
					EndianBitConverter.Little.GetBytes(answer.Passkey.Value).CopyTo(response, union);
					break;
				case BluetoothPairingMethod.NumericComparison or BluetoothPairingMethod.PasskeyNotification:
					EndianBitConverter.Little.GetBytes(request.Number ?? 0).CopyTo(response, union);
					break;
				default:
					throw new ArgumentException($"Pairing by {request.Method} is not supported.", nameof(request));
			}
			return response;
		}

		/// <summary>Reads the request Windows passes the pairing callback.</summary>
		internal static WindowsBluetoothPairingRequest ReadPairingRequest(IntPtr callbackParameters, WindowsBluetoothRadio radio) {
			// The device comes first, then the method, the device's capability and the number, each 32 bits.
			var info = Marshal.PtrToStructure<WinAPI.BTHPROPS.BLUETOOTH_DEVICE_INFO>(callbackParameters);
			var method = (BluetoothPairingMethod)Marshal.ReadInt32(callbackParameters, WinAPI.BTHPROPS.BLUETOOTH_AUTHENTICATION_CALLBACK_PARAMS_METHOD_OFFSET);
			var capability = (BluetoothIoCapability)Marshal.ReadInt32(callbackParameters, WinAPI.BTHPROPS.BLUETOOTH_AUTHENTICATION_CALLBACK_PARAMS_IO_CAPABILITY_OFFSET);
			var number = (uint)Marshal.ReadInt32(callbackParameters, WinAPI.BTHPROPS.BLUETOOTH_AUTHENTICATION_CALLBACK_PARAMS_NUMBER_OFFSET);
			var hasNumber = method is BluetoothPairingMethod.NumericComparison or BluetoothPairingMethod.PasskeyNotification;
			return new WindowsBluetoothPairingRequest(ToDevice(info, radio), method, capability, hasNumber ? number : null);
		}

		// Registers for the device's pairing requests, asks Windows to pair and answers each request as the user does.
		private static bool Pair(WindowsBluetoothDevice device, Func<WindowsBluetoothPairingRequest, CancellationToken, Task<WindowsBluetoothPairingAnswer>> answer,
			CancellationToken cancellationToken) => WithRadios(radios => {
			// The radio that knows the device pairs with it, and answers are sent through it until Windows stops waiting.
			var radio = ChooseRadio(radios, device.RadioAddress);
			var info = NewDeviceInfo(device.Address);
			var answering = Task.CompletedTask;
			var answeringLock = new object();
			WinAPI.BTHPROPS.PFN_AUTHENTICATION_CALLBACK_EX callback = (registrationContext, parameters) => {
				// The request is read now, while its memory is Windows', and answered on a worker so that Windows' thread returns at once.
				var request = ReadPairingRequest(parameters, radio.Info);
				lock (answeringLock)
					answering = answering.ContinueWith(previous => Answer(radio, request, answer, cancellationToken), TaskScheduler.Default).Unwrap();
				return true;
			};
			var registered = WinAPI.BTHPROPS.BluetoothRegisterForAuthenticationEx(ref info, out var registration, callback, IntPtr.Zero);
			if (registered != 0)
				throw new Win32Exception((int)registered);

			// Windows blocks until the pairing ends; the answers in flight are waited for before the radio closes.
			try {
				var error = WinAPI.BTHPROPS.BluetoothAuthenticateDeviceEx(IntPtr.Zero, radio.Handle.DangerousGetHandle(), ref info, IntPtr.Zero,
					WinAPI.BTHPROPS.AUTHENTICATION_REQUIREMENTS.MITMProtectionRequiredGeneralBonding);
				Task last;
				lock (answeringLock)
					last = answering;
				Tools.Exceptions.ExecuteIgnoringException(() => last.Wait(CancellationToken.None));
				if (error is 0 or ErrorNoMoreItems)
					return true;
				if (error == ErrorCancelled)
					return false;
				throw new Win32Exception((int)error);
			} finally {
				WinAPI.BTHPROPS.BluetoothUnregisterAuthentication(registration);
				GC.KeepAlive(callback);
			}
		});

		// Asks the user and sends the answer; a failure or a cancellation refuses the pairing.
		private static async Task Answer(OpenRadio radio, WindowsBluetoothPairingRequest request,
			Func<WindowsBluetoothPairingRequest, CancellationToken, Task<WindowsBluetoothPairingAnswer>> answer, CancellationToken cancellationToken) {
			// Out-of-band keys are not offered, so such a request is refused without asking.
			WindowsBluetoothPairingAnswer given = null;
			if (request.Method != BluetoothPairingMethod.OutOfBand)
				await Tools.Exceptions.ExecuteCapturingExceptionAsync(async () => given = await answer(request, cancellationToken).ConfigureAwait(false))
					.ConfigureAwait(false);
			given ??= WindowsBluetoothPairingAnswer.Reject();

			// An answer that lacks what its method needs is sent as a refusal.
			byte[] response = null;
			Tools.Exceptions.ExecuteCapturingException(() => response = BuildPairingResponse(request.Device.Address, request, given), out _);
			response ??= BuildPairingResponse(request.Device.Address, request, WindowsBluetoothPairingAnswer.Reject());
			WinAPI.BTHPROPS.BluetoothSendAuthenticationResponseEx(radio.Handle.DangerousGetHandle(), response);
		}
	}
}
