using Core.Model.Exceptions;
using Core.Model.Pressure;
using Core.Model.Reports;
using System;
using System.Collections.Generic;
using System.Text;
using System.Timers;
using Tomlyn;
using Tomlyn.Model;

namespace Calibration.IO.toml
{
    public static class Reader
    {
        public static Identification ReadId(string path)
        {
            var text = File.ReadAllText(path);

            TomlTable root = TomlSerializer.Deserialize<TomlTable>(text, CalibrationTomlContext.Default.TomlTable)
                ?? throw new FileErrorException("Файл пустой или неверный формат");

            var identificationBlock = (TomlTable)root["identification"];

            TomlDateTime? time = null;
            try
            {
                time = (TomlDateTime)identificationBlock["timestamp"];
            }
            catch 
            { }

            return new Identification(
                time?.DateTime,
                (string)identificationBlock["model"],
                (string)identificationBlock["serial_number"],
                (string)identificationBlock["software_version"],
                (string)identificationBlock["stand_id"],
                (string)identificationBlock["user"]
                );
        }
    }
}
