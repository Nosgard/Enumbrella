# Enumbrella

[![CI](https://github.com/Nosgard/Enumbrella/actions/workflows/ci.yml/badge.svg)](https://github.com/Nosgard/Enumbrella/actions/workflows/ci.yml)

## About

Enumbrella is a NuGet package for ASP.NET Core APIs that build their OpenAPI document with `Microsoft.AspNetCore.OpenApi`. One call to `AddEnumDescriptions()` adds enum values, member names and descriptions to that document.

Without Enumbrella, the document describes an integer enum as `"type": "integer"`. It does not say which values exist or that `1` means `Approved`. With Enumbrella, Scalar shows `1 = Approved`, and client generators such as NSwag name the enum member `Approved` (see [Supported tools](#supported-tools)).

`OrderStatus` from the [sample app](https://github.com/Nosgard/Enumbrella/tree/main/samples/Enumbrella.Sample) in Scalar, without Enumbrella:

![Scalar shows OrderStatus as type integer without any values](https://raw.githubusercontent.com/Nosgard/Enumbrella/11aecf5af154d8568305f88a998b65fe90e88360/docs/images/before.png)

With Enumbrella:

![Scalar shows OrderStatus with the values 0 = Pending, 1 = Approved and 2 = Rejected, each with its description](https://raw.githubusercontent.com/Nosgard/Enumbrella/11aecf5af154d8568305f88a998b65fe90e88360/docs/images/after.png)

## Installation

Add the package to your project:

```shell
dotnet add package Enumbrella
```

Your project needs .NET 10. Enumbrella brings `Microsoft.AspNetCore.OpenApi` 10.0.14 or later with it. If your app gets Enumbrella through a class library, add a reference to `Microsoft.AspNetCore.OpenApi` 10.0.14 or later to the app, or reference Enumbrella in the app directly. Otherwise the build fails with error CS9137 at the `AddOpenApi` call. Enumbrella does not work with Swashbuckle.

## Usage

Call `AddEnumDescriptions()`, the only public method, where you register the OpenAPI document:

```csharp
using Enumbrella;

builder.Services.AddOpenApi(options => options.AddEnumDescriptions());
```

Put `[Description]` on the members you want to explain:

```csharp
using System.ComponentModel;

public enum OrderStatus
{
    [Description("Waiting for approval")]
    Pending,
    [Description("Approved")]
    Approved,
    [Description("Not approved")]
    Rejected,
}
```

Once an endpoint uses `OrderStatus`, its schema in `/openapi/v1.json` looks like this:

```json
{
  "enum": [0, 1, 2],
  "type": "integer",
  "x-enum-varnames": ["Pending", "Approved", "Rejected"],
  "x-enumNames": ["Pending", "Approved", "Rejected"],
  "x-enum-descriptions": ["Waiting for approval", "Approved", "Not approved"]
}
```

- Enumbrella writes the values of an integer enum to `enum` in ascending order.
- `x-enum-varnames` and `x-enumNames` both hold the member names, because tools read one or the other.
- Descriptions come from `[Description]` or an attribute derived from it. Enumbrella does not read XML documentation comments.
- A member without `[Description]` gets an empty string in `x-enum-descriptions`. If no member has one, Enumbrella leaves the list out.

### String enums

For an enum that your API serializes as a string, Enumbrella adds the C# member names and the descriptions. It matches them to the JSON values through your JSON options; naming policies and `[JsonStringEnumMemberName]` carry over.

Register your string converter with `ConfigureHttpJsonOptions` or as an attribute on the enum or the property. If you add it only through `AddControllers().AddJsonOptions()`, the document shows the enum as an integer.

With `JsonStringEnumConverter(JsonNamingPolicy.CamelCase)`, `PaymentMethod` from the sample app looks like this:

```json
{
  "enum": ["card", "invoice", "bankTransfer"],
  "x-enum-varnames": ["Card", "Invoice", "BankTransfer"],
  "x-enumNames": ["Card", "Invoice", "BankTransfer"],
  "x-enum-descriptions": ["Paid by card", "Paid on invoice", "Paid by bank transfer"]
}
```

### Keeping member names out of a public document

To keep member names and descriptions internal, register Enumbrella on a second document only:

```csharp
builder.Services.AddOpenApi("public");
builder.Services.AddOpenApi("internal", options => options.AddEnumDescriptions());
```

By default, a string enum's values come from its member names, and the public document lists them.

`app.MapOpenApi()` serves both documents. Replace it with one route for each and protect the internal one:

```csharp
app.MapOpenApi("/openapi/{documentName:regex(^public$)}.json");
app.MapOpenApi("/internal/openapi/{documentName:regex(^internal$)}.json")
    .RequireAuthorization("InternalDocs");
```

`InternalDocs` is an authorization policy that your app defines (see [Limit OpenAPI document access to authorized users](https://learn.microsoft.com/aspnet/core/fundamentals/openapi/aspnetcore-openapi?view=aspnetcore-10.0#limit-openapi-document-access-to-authorized-users)). Without `RequireAuthorization`, anyone who knows the address can read the internal document.

## Sample app

[`samples/Enumbrella.Sample`](https://github.com/Nosgard/Enumbrella/tree/main/samples/Enumbrella.Sample) is a small API with an integer enum (`OrderStatus`) and a string enum (`PaymentMethod`), both with descriptions. Run it with a .NET SDK that matches [`global.json`](https://github.com/Nosgard/Enumbrella/blob/main/global.json):

```shell
cd samples/Enumbrella.Sample
dotnet run
```

Open <http://localhost:5080/scalar/> and expand the models.

## Supported tools

Enumbrella 0.1 writes `x-enum-varnames`, `x-enumNames` and `x-enum-descriptions`. Tools differ in which of them they read:

| Tool | Names from | Descriptions from | Written by Enumbrella 0.1 |
|---|---|---|---|
| [Scalar](https://github.com/scalar/scalar/blob/main/documentation/openapi.md#x-enum-varnames) | `x-enum-varnames`, `x-enumNames` | `x-enum-descriptions` | Yes |
| [openapi-generator](https://openapi-generator.tech/docs/templating/#enum) | `x-enum-varnames` | `x-enum-descriptions` | Yes |
| [openapi-typescript](https://openapi-ts.dev/advanced#enum-extensions) | `x-enum-varnames`, `x-enumNames` | `x-enum-descriptions` | Yes |
| [NSwag](https://github.com/RicoSuter/NJsonSchema/wiki/Enums) | `x-enumNames` | `x-enum-descriptions` | Yes |
| [Orval](https://orval.dev/docs/guides/enums) | `x-enumNames`, `x-enum-varnames` | `x-enum-descriptions` | Yes |
| [hey-api](https://github.com/hey-api/hey-api) | `x-enum-varnames`, `x-enumNames` | `x-enum-descriptions` | Yes |
| [Kiota](https://learn.microsoft.com/en-us/openapi/kiota/models#enumerations) | `x-ms-enum` | `x-ms-enum` | No, Enumbrella does not write `x-ms-enum` |

openapi-typescript needs `--enum` to use the names and descriptions, and hey-api needs the [`enums`](https://heyapi.dev/docs/openapi/typescript/plugins/typescript#enums) option.

## Limitations

- Version 0.1 supports only .NET 10 with `Microsoft.AspNetCore.OpenApi` 10.0.14 or later. It does not support .NET 11 yet.
- A trimmed publish reports no trim warning for Enumbrella. In a trimmed app, ASP.NET Core needs a `JsonSerializerContext` that lists your enums, registered with `ConfigureHttpJsonOptions`. Without it, `/openapi/v1.json` returns an error once an endpoint uses one of them.
- `[Flags]` enums stay unchanged.
- An enum that your own `JsonConverter` writes stays unchanged. `JsonStringEnumConverter` and `JsonNumberEnumConverter` do not count as your own.
  - Workaround: register a schema transformer before `AddEnumDescriptions()` that fills in `enum`. Enumbrella adds a name and a description for each entry it can read back through your converter.
- Enumbrella does not correct nullability. If the schema of the enum itself allows `null`, `enum` ends with `null`, and the name and description lists have an empty string at that position.
- If a property or parameter has `[Range]`, `[AllowedValues]` or `[DeniedValues]`, the document lists every value with its name, including the values the rule rejects.
- If two members share a value, the first one declared gives the name. A string enum `{ Credit, CreditCard = 0, Debit }` gets the name lists `["Credit", "Credit", "Debit"]`.
- Descriptions are written unchanged; documentation UIs may render them as Markdown.
- Register your own schema transformers before `AddEnumDescriptions()`. A transformer that runs after it can change the schema again, for example remove a value from `enum` and leave the name lists one entry longer.

## Feedback

Report a bug or ask a question in an [issue](https://github.com/Nosgard/Enumbrella/issues).

## Contributing

Contributions are welcome. Start with [CONTRIBUTING.md](https://github.com/Nosgard/Enumbrella/blob/main/CONTRIBUTING.md), and report vulnerabilities as [SECURITY.md](https://github.com/Nosgard/Enumbrella/blob/main/SECURITY.md) describes.

## License

Enumbrella is licensed under the [MIT](https://github.com/Nosgard/Enumbrella/blob/main/LICENSE) license.
