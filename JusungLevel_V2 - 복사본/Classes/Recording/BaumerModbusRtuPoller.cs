using System;
using System.Collections.Generic;
using System.IO.Ports;

namespace JusungLevel_V2.Classes.Recording
{
    public class BaumerModbusRtuPoller
    {
        private const byte FunctionReadInputRegisters = 0x04;
        private const ushort DistanceRegisterAddress = 0x00CA;
        private const ushort DistanceRegisterCount = 0x0002;
        private const int ResponseLength = 9;
        private readonly byte[] _slaveIds;
        private byte[] _targetSlaveIds;
        private readonly List<byte> _rxBuffer = new List<byte>();
        private readonly double[] _values;
        private readonly bool[] _receivedChannels;
        private int _nextTargetIndex;

        public BaumerModbusRtuPoller()
            : this(new byte[] { 1, 2, 3, 4 })
        {
        }

        public BaumerModbusRtuPoller(byte[] slaveIds)
        {
            if (slaveIds == null || slaveIds.Length < 1 || slaveIds.Length > 6)
            {
                throw new ArgumentException("Baumer polling requires 1 to 6 slave IDs.", "slaveIds");
            }

            _slaveIds = slaveIds;
            _targetSlaveIds = slaveIds;
            _values = new double[slaveIds.Length];
            _receivedChannels = new bool[slaveIds.Length];
        }

        public bool HasFrame { get; private set; }
        public SerialSensorFrame LastFrame { get; private set; }

        public void Reset()
        {
            _rxBuffer.Clear();
            _nextTargetIndex = 0;
            HasFrame = false;
            LastFrame = null;

            for (int i = 0; i < _values.Length; i++)
            {
                _values[i] = double.NaN;
                _receivedChannels[i] = false;
            }
        }

        public void SetTarget(SensorChannelSelection channel)
        {
            if (channel == SensorChannelSelection.All)
            {
                _targetSlaveIds = (byte[])_slaveIds.Clone();
            }
            else
            {
                _targetSlaveIds = new byte[] { (byte)channel };
            }

            Reset();
        }

        public bool IsAllChannelTarget
        {
            get { return _targetSlaveIds.Length == _slaveIds.Length; }
        }

        public void SendNextRequest(SerialPort serialPort)
        {
            byte slaveId = _targetSlaveIds[_nextTargetIndex];
            byte[] request = BuildDistanceRequest(slaveId);
            serialPort.Write(request, 0, request.Length);
        }

        public bool AppendReceivedBytes(byte[] data, out int channelIndex, out double distance, out SerialSensorFrame frame)
        {
            channelIndex = -1;
            distance = double.NaN;
            frame = null;

            if (data == null || data.Length == 0)
            {
                return false;
            }

            _rxBuffer.AddRange(data);

            while (_rxBuffer.Count >= ResponseLength)
            {
                int startIndex = FindResponseStart();

                if (startIndex < 0)
                {
                    TrimToPossibleHeader();
                    return false;
                }

                if (startIndex > 0)
                {
                    _rxBuffer.RemoveRange(0, startIndex);
                }

                if (_rxBuffer.Count < ResponseLength)
                {
                    return false;
                }

                byte[] response = _rxBuffer.GetRange(0, ResponseLength).ToArray();

                if (!IsValidResponse(response))
                {
                    _rxBuffer.RemoveAt(0);
                    continue;
                }

                _rxBuffer.RemoveRange(0, ResponseLength);
                StoreDistance(response, out channelIndex, out distance);

                if (AllChannelsMeasured())
                {
                    LastFrame = CreateFrameFromValues();
                    HasFrame = true;
                    frame = LastFrame;
                    return true;
                }

                return true;
            }

            return false;
        }

        private void StoreDistance(byte[] response, out int channelIndex, out double distance)
        {
            byte slaveId = response[0];
            channelIndex = Array.IndexOf(_slaveIds, slaveId);
            distance = double.NaN;

            if (channelIndex < 0)
            {
                return;
            }

            ushort lowRegister = (ushort)((response[3] << 8) | response[4]);
            ushort highRegister = (ushort)((response[5] << 8) | response[6]);
            distance = ToFloat(lowRegister, highRegister);
            _values[channelIndex] = distance;
            _receivedChannels[channelIndex] = true;

            int targetIndex = Array.IndexOf(_targetSlaveIds, slaveId);

            if (targetIndex >= 0)
            {
                _nextTargetIndex = (targetIndex + 1) % _targetSlaveIds.Length;
            }
        }

        private bool AllChannelsMeasured()
        {
            for (int i = 0; i < _targetSlaveIds.Length; i++)
            {
                int channelIndex = Array.IndexOf(_slaveIds, _targetSlaveIds[i]);

                if (channelIndex < 0 || !_receivedChannels[channelIndex])
                {
                    return false;
                }
            }

            return true;
        }

        private int FindResponseStart()
        {
            for (int i = 0; i <= _rxBuffer.Count - 3; i++)
            {
                if (Array.IndexOf(_targetSlaveIds, _rxBuffer[i]) >= 0
                    && _rxBuffer[i + 1] == FunctionReadInputRegisters
                    && _rxBuffer[i + 2] == 0x04)
                {
                    return i;
                }
            }

            return -1;
        }

        private void TrimToPossibleHeader()
        {
            while (_rxBuffer.Count > 2)
            {
                _rxBuffer.RemoveAt(0);
            }
        }

        private static bool IsValidResponse(byte[] response)
        {
            if (response.Length != ResponseLength
                || response[1] != FunctionReadInputRegisters
                || response[2] != 0x04)
            {
                return false;
            }

            ushort expectedCrc = CalculateCrc(response, 0, ResponseLength - 2);
            ushort actualCrc = (ushort)(response[ResponseLength - 2] | (response[ResponseLength - 1] << 8));
            return expectedCrc == actualCrc;
        }

        private static byte[] BuildDistanceRequest(byte slaveId)
        {
            byte[] request = new byte[]
            {
                slaveId,
                FunctionReadInputRegisters,
                (byte)(DistanceRegisterAddress >> 8),
                (byte)(DistanceRegisterAddress & 0xFF),
                (byte)(DistanceRegisterCount >> 8),
                (byte)(DistanceRegisterCount & 0xFF),
                0x00,
                0x00
            };

            ushort crc = CalculateCrc(request, 0, request.Length - 2);
            request[request.Length - 2] = (byte)(crc & 0xFF);
            request[request.Length - 1] = (byte)(crc >> 8);
            return request;
        }

        private static ushort CalculateCrc(byte[] data, int offset, int count)
        {
            ushort crc = 0xFFFF;

            for (int i = offset; i < offset + count; i++)
            {
                crc ^= data[i];

                for (int bit = 0; bit < 8; bit++)
                {
                    if ((crc & 0x0001) != 0)
                    {
                        crc = (ushort)((crc >> 1) ^ 0xA001);
                    }
                    else
                    {
                        crc >>= 1;
                    }
                }
            }

            return crc;
        }

        private static float ToFloat(ushort lowRegister, ushort highRegister)
        {
            byte[] bytes = new byte[4];
            bytes[0] = (byte)(lowRegister & 0xFF);
            bytes[1] = (byte)(lowRegister >> 8);
            bytes[2] = (byte)(highRegister & 0xFF);
            bytes[3] = (byte)(highRegister >> 8);
            return BitConverter.ToSingle(bytes, 0);
        }

        private SerialSensorFrame CreateFrameFromValues()
        {
            return SerialSensorFrame.Create(
                GetValue(0),
                GetValue(1),
                GetValue(2),
                GetValue(3),
                GetValue(4),
                GetValue(5));
        }

        private double GetValue(int index)
        {
            return index < _values.Length ? _values[index] : double.NaN;
        }
    }
}




