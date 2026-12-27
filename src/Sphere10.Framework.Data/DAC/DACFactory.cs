// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Data;

public static class DACFactory {

	public static IDAC CreateDAC(DBMSType dbmsType, string connectionString, ILogger logger = null) {
		// The constructor is found by its arguments' types, which a null has none of, so no logger is passed as the one a DAC uses for none
		logger ??= new NoOpLogger();
		switch (dbmsType) {

			case DBMSType.SQLServer:
				return (IDAC)TypeActivator.Activate("Sphere10.Framework.Data.MSSQLDAC", "Sphere10.Framework.Data.MSSQL", connectionString, logger);

			case DBMSType.Sqlite:
				return (IDAC)TypeActivator.Activate("Sphere10.Framework.Data.SqliteDAC", "Sphere10.Framework.Data.Sqlite", connectionString, logger);

			case DBMSType.Firebird:
			case DBMSType.FirebirdFile:
				return (IDAC)TypeActivator.Activate("Sphere10.Framework.Data.FirebirdDAC", "Sphere10.Framework.Data.Firebird", connectionString, logger);

			case DBMSType.PostgreSQL:
				return (IDAC)TypeActivator.Activate("Sphere10.Framework.Data.PostgreSQLDAC", "Sphere10.Framework.Data.PostgreSQL", connectionString, logger);

			case DBMSType.MySQL:
				return (IDAC)TypeActivator.Activate("Sphere10.Framework.Data.MySQLDAC", "Sphere10.Framework.Data.MySQL", connectionString, logger);

			case DBMSType.Oracle:
				return (IDAC)TypeActivator.Activate("Sphere10.Framework.Data.OracleDAC", "Sphere10.Framework.Data.Oracle", connectionString, logger);

			default:
				throw new NotSupportedException(dbmsType.ToString());
		}
	}
}

