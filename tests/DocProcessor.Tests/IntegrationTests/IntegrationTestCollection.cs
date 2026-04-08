namespace DocProcessor.Tests.IntegrationTests;

/// <summary>
/// Collection definition to prevent parallel execution of integration tests.
/// All integration test classes that use TestWebApplicationFactory should be in this collection.
/// </summary>
[CollectionDefinition("Integration")]
public class IntegrationTestCollection : ICollectionFixture<TestWebApplicationFactory>;
