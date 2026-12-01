# Bluetooth

Reads this computer's classic Bluetooth radios, the devices they remember and the radio's driver, searches for devices in range, lists the services a device offers and which of them Windows has enabled, enables and disables a service, lists Bluetooth COM ports, removes a device and pairs with one.

`Tools.Windows.Bluetooth` calls the classic Bluetooth API of `bthprops.cpl`. `GetRadios` returns a `WindowsBluetoothRadio` for each radio: its name and address, the `BluetoothClassOfDevice` it announces, its maker's company identifier, whether other devices can find it and connect to it, and from its driver (`IOCTL_BTH_GET_LOCAL_INFO`) the LMP and HCI versions and the `BluetoothLmpFeatures` the controller supports. A driver that does not answer leaves those three null. `GetDevices` returns a `WindowsBluetoothDevice` for each device the radios remember, have paired or are connected to, with its class, flags, last-seen and last-used times and the radio that knows it. Neither sends anything over the air. A computer without a radio, or with Bluetooth switched off, has no radios and no devices. `GetRadioDrivers` reads the radio's installed driver from Windows' Bluetooth device class and leaves out Windows' own Bluetooth enumerators.

```csharp
var radios = await Task.Run(() => Tools.Windows.Bluetooth.GetRadios());
foreach (var radio in radios)
	Console.WriteLine($"{radio.Name} {radio.Address} LMP {radio.LmpVersion} discoverable {radio.IsDiscoverable}");
foreach (var device in await Task.Run(() => Tools.Windows.Bluetooth.GetDevices()))
	Console.WriteLine($"{device.Name} {device.Address} {device.ClassOfDevice.MajorClass} paired {device.IsAuthenticated}");
```

`SearchDevices(radioAddress, duration)` searches for devices in range and returns those that answered, remembered or not. Windows counts a search in units of `InquiryUnit` (1.28 seconds), from one to 48, and the call blocks for the whole search. Windows lists a remembered device whether or not it answered, so only one whose last-seen time falls within the search is kept. Windows does not say whether those times are UTC or local, so a time in range either way counts. `WindowsBluetoothDiscoveryDataSource` runs a search in rounds of `RoundTime` (2.56 seconds) for its `SearchTime` and serves each device once, as a `WindowsBluetoothDiscoveredDevice` with the time its round ended. It is a core [`SteppedDataSourceBase<TResult>`](../../Sphere10.Framework/DataSource/SteppedDataSourceBase.cs), so `StartAsync`, `Cancel`, `Finished` and `Results` work as they do for the network probes. A round cannot be interrupted once Windows has begun it, so a cancellation takes effect when the round in progress ends.

```csharp
await using var search = Tools.Windows.Bluetooth.CreateDiscoveryDataSource(null, TimeSpan.FromSeconds(10));
search.Changed += () => Console.WriteLine($"{search.Results.Length} found after {search.Elapsed.TotalSeconds:N0} s");
await search.StartAsync();
await search.Finished;
```

A device's services come from two places. `GetEnabledServices` lists the service classes Windows has enabled for the device (`BluetoothEnumerateInstalledServices`). `GetServiceRecords` reads the records the device publishes through SDP, by a Winsock lookup in the Bluetooth name space. Windows answers from what it remembers of a paired device, and `askDevice` makes it ask the device itself, which needs it in range. `GetServices(device, out recordsError)` lists both as `WindowsBluetoothService` rows: each record with its class, name, protocol, L2CAP PSM or RFCOMM channel and whether Windows enabled it, then each enabled service no record covers. When the records cannot be read, the enabled services are still listed and `recordsError` says why the rest are missing. `SetServiceEnabled` enables or disables one service (`BluetoothSetServiceState`), so that Windows installs or removes the driver that uses it.

A record is a `BluetoothServiceRecord` holding its `BluetoothSdpAttribute`s as the device sent them, each value a `BluetoothSdpElement` with its type, size index and either its bytes or its contained elements. `BluetoothServiceRecordSerializer` and `BluetoothSdpElementSerializer` read and write them big-endian, unchanged, and refuse damaged data with `InvalidDataException`. The record's properties read the attributes every record has: `Handle`, `ServiceClasses`, `ServiceName` in its first language, `L2capPsm` and `RfcommChannel`. `BluetoothUuids` holds the base UUID, converts short UUIDs and names the L2CAP, RFCOMM and Serial Port UUIDs.

`PairAsync(device, answer)` pairs with a device. It registers for the device's pairing requests, so Windows asks the caller instead of showing its own wizard, and `answer` receives a `WindowsBluetoothPairingRequest` once: the `BluetoothPairingMethod`, the device's `BluetoothIoCapability` and, for a numeric comparison or a passkey to type on the device, the six-digit number. `ShowsNumber` says whether the user has a number to check, which a device with no display does not ("just works"). The `WindowsBluetoothPairingAnswer` accepts, refuses or gives a PIN or passkey. It answers true when the device is paired, also when it already was, and false when the user or the device refused. Out-of-band pairing is refused. `RemoveDevice` makes Windows forget a device and its pairing.

`GetComPorts` lists the serial ports Windows made for Bluetooth serial services, from the `BTHENUM` device keys, as `WindowsBluetoothComPort` rows: the port name, whether it is incoming, the device an outgoing port connects to, the service class, and whether the port exists now.

`WindowsBluetoothRadioDataSource`, `WindowsBluetoothDeviceDataSource`, `WindowsBluetoothComPortDataSource` and `WindowsBluetoothServiceDataSource` are read-only `ListDataSource` inventories created through `CreateRadioDataSource`, `CreateDeviceDataSource`, `CreateComPortDataSource` and `CreateServiceDataSource(device)`. Each reads once, on its first load. The service source keeps `RecordsError` from that load. Every read and change has an `...Async` twin that runs on a worker, and the synchronous calls assert in debug builds when called on the main thread. Bluetooth Low Energy advertisements, signal strength and GATT need Windows' WinRT API and are not here.

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`BluetoothAddress`](BluetoothAddress.cs) | record struct | A 48-bit device address, read with colons, dashes or no separators and written as AA:BB:CC:DD:EE:FF |
| [`BluetoothClassOfDevice`](BluetoothClassOfDevice.cs) | record struct | The 24 bits a device announces: its major class, minor class and service classes |
| [`BluetoothIoCapability`](BluetoothIoCapability.cs) | enum | What a device can show and accept while pairing, with Windows' values |
| [`BluetoothLmpFeatures`](BluetoothLmpFeatures.cs) | enum | Page 0 of a controller's LMP feature mask, as flags with their names |
| [`BluetoothMajorDeviceClass`](BluetoothMajorDeviceClass.cs) | enum | The kind of device a class of device names, with the assigned numbers |
| [`BluetoothPairingMethod`](BluetoothPairingMethod.cs) | enum | How a pairing is confirmed: PIN, out of band, numeric comparison, passkey notification or passkey |
| [`BluetoothSdpAttribute`](BluetoothSdpAttribute.cs) | record | One attribute of a service record: its identifier and value |
| [`BluetoothSdpElement`](BluetoothSdpElement.cs) | record | One SDP data element as it was read, with its typed value or contained elements |
| [`BluetoothSdpElementSerializer`](BluetoothSdpElementSerializer.cs) | class | Reads and writes one SDP data element, refusing damaged data |
| [`BluetoothSdpElementType`](BluetoothSdpElementType.cs) | enum | The type of an SDP data element |
| [`BluetoothServiceClasses`](BluetoothServiceClasses.cs) | enum | The service classes a class of device announces, as its bits |
| [`BluetoothServiceProtocol`](BluetoothServiceProtocol.cs) | enum | The protocol a service is reached over: L2CAP or RFCOMM |
| [`BluetoothServiceRecord`](BluetoothServiceRecord.cs) | record | One service record's attributes, with its handle, classes, name, PSM and channel |
| [`BluetoothServiceRecordSerializer`](BluetoothServiceRecordSerializer.cs) | class | Reads and writes a service record as the sequence SDP sends |
| [`BluetoothUuids`](BluetoothUuids.cs) | static class | The base UUID, short UUID conversion and the L2CAP, RFCOMM and Serial Port UUIDs |
| [`WindowsBluetoothComPort`](WindowsBluetoothComPort.cs) | record | A Bluetooth serial port: name, direction, device, service and whether it exists now |
| [`WindowsBluetoothComPortDataSource`](WindowsBluetoothComPortDataSource.cs) | class | Read-only data source over the Bluetooth COM ports, read on its first load |
| [`WindowsBluetoothDevice`](WindowsBluetoothDevice.cs) | record | A device as a radio knows it: address, name, class, flags, times and radio |
| [`WindowsBluetoothDeviceDataSource`](WindowsBluetoothDeviceDataSource.cs) | class | Read-only data source over the remembered devices, read on its first load |
| [`WindowsBluetoothDiscoveredDevice`](WindowsBluetoothDiscoveredDevice.cs) | record | A device a search found, with the time its round ended |
| [`WindowsBluetoothDiscoveryDataSource`](WindowsBluetoothDiscoveryDataSource.cs) | class | A search run in rounds that serves each device once as it is found |
| [`WindowsBluetoothPairingAnswer`](WindowsBluetoothPairingAnswer.cs) | record | The user's answer to a pairing request: accept, refuse, a PIN or a passkey |
| [`WindowsBluetoothPairingRequest`](WindowsBluetoothPairingRequest.cs) | record | What a device asks while pairing: method, capability and the number to show |
| [`WindowsBluetoothRadio`](WindowsBluetoothRadio.cs) | record | A local radio: name, address, class, maker, versions, features and whether it can be found and connected to |
| [`WindowsBluetoothRadioDataSource`](WindowsBluetoothRadioDataSource.cs) | class | Read-only data source over the radios, read on its first load |
| [`WindowsBluetoothRadioDriver`](WindowsBluetoothRadioDriver.cs) | record | The driver installed for a radio: description, provider, version, date, INF and hardware identifier |
| [`WindowsBluetoothService`](WindowsBluetoothService.cs) | record | One service of a device: class, name, whether Windows enabled it, protocol, PSM or channel and its record |
| [`WindowsBluetoothServiceDataSource`](WindowsBluetoothServiceDataSource.cs) | class | Read-only data source over one device's services, keeping why records were missing |
| [`Tools.Windows.Bluetooth`](WindowsBluetoothUtil.cs) | static class | Radios, devices, searches and removal, with services and SDP records in [WindowsBluetoothUtil.Services.cs](WindowsBluetoothUtil.Services.cs), pairing in [WindowsBluetoothUtil.Pairing.cs](WindowsBluetoothUtil.Pairing.cs) and COM ports and radio drivers in [WindowsBluetoothUtil.Registry.cs](WindowsBluetoothUtil.Registry.cs), each with an `...Async` twin |
