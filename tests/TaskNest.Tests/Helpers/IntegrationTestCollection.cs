namespace TaskNest.Tests.Helpers;

/// <summary>
/// Tüm integration test sınıfları bu collection'a ait olmalı.
/// xUnit: aynı collection içindeki test SINIFLARI paralel çalışmaz.
/// Statik Serilog ve JWT state çakışmasını önler.
/// Her sınıf yine kendi IClassFixture ile ayrı DB kullanır.
/// </summary>
[CollectionDefinition("Integration")]
public class IntegrationTestCollection;
