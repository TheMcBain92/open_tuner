using System;

namespace opentuner.MediaSources.Minitiouner.HardwareInterfaces
{
    /// <summary>
    /// Minimal SSD1306 128x64 I2C display driver.
    /// The I2C address is a 7-bit address, not the shifted bus byte.
    /// </summary>
    public class SSD1306Display
    {
        public const byte DefaultAddress = 0x3C;

        private const int Width = 128;
        private const int Pages = 8;
        private const int MaxDataPerTransfer = 19;

        private readonly MTHardwareInterface hardware;
        private readonly byte address;

        public SSD1306Display(MTHardwareInterface hardware, byte address = DefaultAddress)
        {
            if (hardware == null)
                throw new ArgumentNullException("hardware");

            this.hardware = hardware;
            this.address = address;
        }

        public byte Initialize()
        {
            // SSD1306 initialisation for a 128x64 panel with the internal
            // charge pump and page addressing mode.
            byte[] commands = new byte[]
            {
                0xAE,       // Display off
                0xD5, 0x80, // Display clock
                0xA8, 0x3F, // Multiplex ratio: 1/64
                0xD3, 0x00, // Display offset
                0x40,       // Start line
                0x8D, 0x14, // Enable charge pump
                0x20, 0x02, // Page addressing mode
                0xA1,       // Segment remap
                0xC8,       // COM scan direction
                0xDA, 0x12, // COM pin configuration
                0x81, 0x7F, // Contrast
                0xD9, 0xF1, // Pre-charge period
                0xDB, 0x40, // VCOMH deselect level
                0xA4,       // Resume RAM display
                0xA6,       // Normal (not inverted)
                0xAF        // Display on
            };

            byte err = WriteCommands(commands);
            if (err != 0)
                return err;

            err = Clear();
            if (err != 0)
                return err;

            return DrawTestMessage();
        }

        public byte Clear()
        {
            byte[] zeros = new byte[Width];

            for (byte page = 0; page < Pages; page++)
            {
                byte err = SetPageAndColumn(page, 0);
                if (err != 0)
                    return err;

                err = WriteData(zeros, 0, zeros.Length);
                if (err != 0)
                    return err;
            }

            return 0;
        }

        private byte DrawTestMessage()
        {
            const string message = "OLED OK";
            const int CharacterWidth = 6;
            int x = (Width - (message.Length * CharacterWidth)) / 2;
            byte[] pixels = new byte[message.Length * CharacterWidth];

            for (int character = 0; character < message.Length; character++)
            {
                byte[] glyph = GetGlyph(message[character]);
                Array.Copy(glyph, 0, pixels, character * CharacterWidth, glyph.Length);
                pixels[(character * CharacterWidth) + 5] = 0x00;
            }

            byte err = SetPageAndColumn(3, (byte)x);
            if (err != 0)
                return err;

            return WriteData(pixels, 0, pixels.Length);
        }

        private byte SetPageAndColumn(byte page, byte column)
        {
            byte[] commands = new byte[]
            {
                (byte)(0xB0 | page),
                (byte)(column & 0x0F),
                (byte)(0x10 | (column >> 4))
            };

            return WriteCommands(commands);
        }

        private byte WriteCommands(byte[] commands)
        {
            int offset = 0;

            while (offset < commands.Length)
            {
                int count = Math.Min(MaxDataPerTransfer, commands.Length - offset);
                byte[] packet = new byte[count + 1];
                packet[0] = 0x00; // SSD1306 command stream control byte
                Array.Copy(commands, offset, packet, 1, count);

                byte err = hardware.i2c_write(address, packet);
                if (err != 0)
                    return err;

                offset += count;
            }

            return 0;
        }

        private byte WriteData(byte[] data, int offset, int length)
        {
            while (length > 0)
            {
                int count = Math.Min(MaxDataPerTransfer, length);
                byte[] packet = new byte[count + 1];
                packet[0] = 0x40; // SSD1306 display data control byte
                Array.Copy(data, offset, packet, 1, count);

                byte err = hardware.i2c_write(address, packet);
                if (err != 0)
                    return err;

                offset += count;
                length -= count;
            }

            return 0;
        }

        private static byte[] GetGlyph(char character)
        {
            // Five-column, seven-pixel-high glyphs for the initial hardware test.
            switch (character)
            {
                case 'O': return new byte[] { 0x3E, 0x41, 0x41, 0x41, 0x3E };
                case 'L': return new byte[] { 0x7F, 0x40, 0x40, 0x40, 0x40 };
                case 'E': return new byte[] { 0x7F, 0x49, 0x49, 0x49, 0x41 };
                case 'D': return new byte[] { 0x7F, 0x41, 0x41, 0x22, 0x1C };
                case 'K': return new byte[] { 0x7F, 0x08, 0x14, 0x22, 0x41 };
                case ' ': return new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00 };
                default: return new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00 };
            }
        }
    }
}
