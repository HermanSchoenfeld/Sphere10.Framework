// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

// Runs the forms script's checks over the shared validation cases, as FormScriptTests prepares them, and writes the messages of each
// case as JSON. Arguments: the path of forms.js, the path of the prepared cases, the path to write the results to.
"use strict";
const fs = require("fs");
const [scriptPath, casesPath, resultsPath] = process.argv.slice(2);
const forms = require(scriptPath);
const cases = JSON.parse(fs.readFileSync(casesPath, "utf8"));
const results = cases.map(item => ({ name: item.name, messages: forms.validateAll(item.specs, item.values, item.uploads) }));
fs.writeFileSync(resultsPath, JSON.stringify(results), "utf8");
