using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Contracts.Application;
using DAL;
using DTO.Web;
using DTO.Web.Mappers;
using GameBrain;
using Microsoft.Extensions.DependencyInjection;

namespace Tests.Api;

/// <summary>The REST API end to end: auth contract, permissions, participation, moves, versions and errors.</summary>
public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly ConfigurationRequestDto ValidConfiguration = new("Big", 6, 6, 3, 0, 0, 4, 4);

    private HttpClient Player(Guid? sub = null, string name = "Player") =>
        factory.ClientFor(sub ?? Guid.NewGuid(), name, ApiFactory.PlayerPermissions);

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    private static async Task<(HttpStatusCode Status, string? Code, string? Detail)> ProblemAsync(HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return (response.StatusCode,
            problem.RootElement.TryGetProperty("code", out var code) ? code.GetString() : null,
            problem.RootElement.TryGetProperty("detail", out var detail) ? detail.GetString() : null);
    }

    private static async Task<GameViewDto> CreateGameAsync(HttpClient client, EGameMode mode,
        EAiDifficulty? xDifficulty = null, EAiDifficulty? oDifficulty = null) =>
        await ReadAsync<GameViewDto>(await client.PostAsJsonAsync("/api/v1/games",
            new CreateGameRequestDto("Test game", AppDbContext.ClassicalConfigurationId, mode, xDifficulty, oDifficulty),
            Json));

    private static Task<HttpResponseMessage> PlaceAsync(HttpClient client, GameViewDto game, int x, int y,
        string? version = null) =>
        client.PostAsJsonAsync($"/api/v1/games/{game.Id}/moves",
            new MoveRequestDto("place", x, y, null, null, null, null, version ?? game.Version), Json);

    [Fact]
    public async Task NoToken_Returns401ProblemDetails()
    {
        var response = await factory.CreateClient().GetAsync("/api/v1/games");

        Assert.Equal(HttpStatusCode.Unauthorized, (await ProblemAsync(response)).Status);
    }

    [Fact]
    public async Task TokenForAnotherAudience_Returns401()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer",
            ApiFactory.Token(Guid.NewGuid(), "X", ApiFactory.PlayerPermissions, audience: "tictactwo-web"));

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/me")).StatusCode);
    }

    public static TheoryData<string, string, string> ProtectedEndpoints => new()
    {
        { "GET", "/api/v1/games", "games.view" },
        { "GET", $"/api/v1/games/{Guid.NewGuid()}", "games.view" },
        { "POST", "/api/v1/games", "games.create" },
        { "POST", $"/api/v1/games/{Guid.NewGuid()}/join", "games.play" },
        { "POST", $"/api/v1/games/{Guid.NewGuid()}/moves", "games.play" },
        { "POST", $"/api/v1/games/{Guid.NewGuid()}/advance", "games.play" },
        { "DELETE", $"/api/v1/games/{Guid.NewGuid()}", "games.play" },
        { "POST", "/api/v1/configurations", "configurations.create" },
        { "PUT", $"/api/v1/configurations/{Guid.NewGuid()}", "configurations.edit" },
        { "DELETE", $"/api/v1/configurations/{Guid.NewGuid()}", "configurations.delete" },
    };

    [Theory]
    [MemberData(nameof(ProtectedEndpoints))]
    public async Task EachEndpoint_Returns403WithoutItsPermission_AndPassesAuthorizationWithIt(string method,
        string path, string permission)
    {
        var withoutPermission = factory.ClientFor(Guid.NewGuid(), "No perm",
            ApiFactory.AdminPermissions.Where(p => p != permission));
        var onlyPermission = factory.ClientFor(Guid.NewGuid(), "Only perm", [permission]);

        var denied = await withoutPermission.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));
        var allowed = await onlyPermission.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));

        Assert.Equal(HttpStatusCode.Forbidden, (await ProblemAsync(denied)).Status);
        Assert.NotEqual(HttpStatusCode.Forbidden, allowed.StatusCode);
        Assert.NotEqual(HttpStatusCode.Unauthorized, allowed.StatusCode);
    }

    [Fact]
    public async Task Me_CreatesAppUserFromTokenAndUpdatesItsName()
    {
        var sub = Guid.NewGuid();

        var first = await ReadAsync<AppUserDto>(await Player(sub, "Alice").GetAsync("/api/v1/me"));
        var renamed = await ReadAsync<AppUserDto>(await Player(sub, "Alice Smith").GetAsync("/api/v1/me"));

        Assert.Equal(sub, first.Id);
        Assert.Equal("Alice", first.DisplayName);
        Assert.Equal("Alice Smith", renamed.DisplayName);
    }

    [Fact]
    public async Task OnlyParticipantsOrViewAllMaySeeAndChangeAGame()
    {
        var owner = Player();
        var game = await CreateGameAsync(owner, EGameMode.PlayerVsAi, oDifficulty: EAiDifficulty.Easy);
        var stranger = Player();
        var admin = factory.ClientFor(Guid.NewGuid(), "Admin", ApiFactory.AdminPermissions);

        Assert.Equal(HttpStatusCode.Forbidden, (await ProblemAsync(await stranger.GetAsync($"/api/v1/games/{game.Id}"))).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await ProblemAsync(await PlaceAsync(stranger, game, 0, 0))).Status);
        var strangerDelete = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/games/{game.Id}");
        strangerDelete.Headers.IfMatch.ParseAdd($"\"{game.Version}\"");
        Assert.Equal(HttpStatusCode.Forbidden, (await ProblemAsync(await stranger.SendAsync(strangerDelete))).Status);

        var seenByAdmin = await ReadAsync<GameViewDto>(await admin.GetAsync($"/api/v1/games/{game.Id}"));
        Assert.All(seenByAdmin.Players, p => Assert.False(p.IsMe));
        Assert.False(seenByAdmin.AllowedActions.IsMyTurn);

        var ownerDelete = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/games/{game.Id}");
        ownerDelete.Headers.IfMatch.ParseAdd($"\"{game.Version}\"");
        Assert.Equal(HttpStatusCode.NoContent, (await owner.SendAsync(ownerDelete)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync($"/api/v1/games/{game.Id}")).StatusCode);
    }

    [Fact]
    public async Task NewGame_DescribesPlayersBoardAndAllowedActionsForTheCreator()
    {
        var sub = Guid.NewGuid();
        var game = await CreateGameAsync(Player(sub, "Creator"), EGameMode.PlayerVsAi, oDifficulty: EAiDifficulty.Hard);

        var x = Assert.Single(game.Players, p => p.Piece == EGamePiece.X);
        var o = Assert.Single(game.Players, p => p.Piece == EGamePiece.O);
        Assert.Equal((sub, "Creator", true, (EAiDifficulty?)null), (x.UserId!.Value, x.DisplayName, x.IsMe, x.Difficulty));
        Assert.Equal(("Computer · Hard", EAiDifficulty.Hard, false), (o.DisplayName, o.Difficulty!.Value, o.IsMe));
        Assert.Equal(new AllowedActionsDto(true, 4, false, false, 5), game.AllowedActions);
        Assert.Equal(new GridDto(0, 0, 3), game.Grid);
        Assert.Equal(5, game.Board.Length);
        Assert.Equal(EGameStatus.UnFinished, game.Status);
        Assert.Empty(game.AppliedMoves);
    }

    [Fact]
    public async Task FullGameAgainstTheAi_ComputerRepliesInTheSameRequest()
    {
        var client = Player();
        var game = await CreateGameAsync(client, EGameMode.PlayerVsAi, oDifficulty: EAiDifficulty.Hard);
        var strategy = new RandomAiStrategy(new GameEngine(), new Random(7));
        var moveMapper = new MoveRequestDtoMapper(new MoveDtoMapper());

        for (var turn = 0; turn < 100 && game.Status == EGameStatus.UnFinished; turn++)
        {
            GameState state;
            using (var scope = factory.Services.CreateScope())
            {
                state = (await scope.ServiceProvider.GetRequiredService<IGameService>().GetByIdAsync(game.Id)).Value!.State;
            }

            var request = moveMapper.Map(strategy.ChooseMove(state, EGamePiece.X))! with { ExpectedVersion = game.Version };
            game = await ReadAsync<GameViewDto>(await client.PostAsJsonAsync($"/api/v1/games/{game.Id}/moves", request, Json));

            Assert.Equal(EGamePiece.X, game.AppliedMoves[0].Piece);
            if (game.Status == EGameStatus.UnFinished || game.AppliedMoves.Count == 2)
            {
                Assert.Equal(EGamePiece.O, game.AppliedMoves[1].Piece);
            }
        }

        Assert.NotEqual(EGameStatus.UnFinished, game.Status);
        Assert.False(game.AllowedActions.IsMyTurn);
    }

    [Fact]
    public async Task StaleVersion_Returns409()
    {
        var client = Player();
        var game = await CreateGameAsync(client, EGameMode.PlayerVsAi, oDifficulty: EAiDifficulty.Easy);
        await ReadAsync<GameViewDto>(await PlaceAsync(client, game, 0, 0));

        var stale = await ProblemAsync(await PlaceAsync(client, game, 4, 4));

        Assert.Equal((HttpStatusCode.Conflict, "CONCURRENCY_CONFLICT"), (stale.Status, stale.Code));
    }

    [Fact]
    public async Task MoveOutOfTurn_Returns409()
    {
        var creator = Player();
        var opponent = Player();
        var game = await CreateGameAsync(creator, EGameMode.PlayerVsPlayer);
        game = await ReadAsync<GameViewDto>(await opponent.PostAsync($"/api/v1/games/{game.Id}/join", null));

        var outOfTurn = await ProblemAsync(await PlaceAsync(opponent, game, 0, 0));

        Assert.Equal((HttpStatusCode.Conflict, "NOT_YOUR_TURN"), (outOfTurn.Status, outOfTurn.Code));
    }

    [Fact]
    public async Task IllegalMove_Returns422WithTheEngineReason()
    {
        var client = Player();
        var game = await CreateGameAsync(client, EGameMode.PlayerVsPlayer);

        var outside = await ProblemAsync(await PlaceAsync(client, game, 9, 9));
        var gridMoveTooEarly = await ProblemAsync(await client.PostAsJsonAsync($"/api/v1/games/{game.Id}/moves",
            new MoveRequestDto("moveGrid", 1, 1, null, null, null, null, game.Version), Json));
        var unknownType = await client.PostAsJsonAsync($"/api/v1/games/{game.Id}/moves",
            new MoveRequestDto("jump", 1, 1, null, null, null, null, game.Version), Json);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "ILLEGAL_MOVE", "Coordinates are outside the board"),
            (outside.Status, outside.Code, outside.Detail));
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "The grid can't be moved yet"),
            (gridMoveTooEarly.Status, gridMoveTooEarly.Detail));
        Assert.Equal(HttpStatusCode.BadRequest, unknownType.StatusCode);
    }

    [Fact]
    public async Task JoinFlow_FillsTheOpenSlotOnce()
    {
        var creator = Player();
        var joinerSub = Guid.NewGuid();
        var joiner = Player(joinerSub, "Joiner");
        var late = Player();
        var game = await CreateGameAsync(creator, EGameMode.PlayerVsPlayer);
        var computerGame = await CreateGameAsync(creator, EGameMode.PlayerVsAi);

        var joined = await ReadAsync<GameViewDto>(await joiner.PostAsync($"/api/v1/games/{game.Id}/join", null));
        var lateJoin = await ProblemAsync(await late.PostAsync($"/api/v1/games/{game.Id}/join", null));
        var ownJoin = await ProblemAsync(await creator.PostAsync($"/api/v1/games/{game.Id}/join", null));
        var computerJoin = await ProblemAsync(await late.PostAsync($"/api/v1/games/{computerGame.Id}/join", null));

        var o = Assert.Single(joined.Players, p => p.Piece == EGamePiece.O);
        Assert.Equal((joinerSub, "Joiner", true), (o.UserId!.Value, o.DisplayName, o.IsMe));
        Assert.All(new[] { lateJoin, ownJoin, computerJoin }, p => Assert.Equal(HttpStatusCode.Conflict, p.Status));
        var joinerGames = await ReadAsync<List<GameViewDto>>(await joiner.GetAsync("/api/v1/games?status=UnFinished"));
        Assert.Contains(joinerGames, g => g.Id == game.Id);
    }

    [Fact]
    public async Task Advance_PlaysOneComputerMoveOnlyInComputerGames()
    {
        var client = Player();
        var computerGame = await CreateGameAsync(client, EGameMode.AiVsAi, EAiDifficulty.Easy, EAiDifficulty.Easy);
        var humanGame = await CreateGameAsync(client, EGameMode.PlayerVsPlayer);

        var advanced = await ReadAsync<GameViewDto>(await client.PostAsync($"/api/v1/games/{computerGame.Id}/advance", null));
        var refused = await ProblemAsync(await client.PostAsync($"/api/v1/games/{humanGame.Id}/advance", null));

        Assert.Equal(EGamePiece.X, Assert.Single(advanced.AppliedMoves).Piece);
        Assert.Equal(HttpStatusCode.Conflict, refused.Status);
    }

    [Fact]
    public async Task Configurations_OwnershipVersionsAndValidation()
    {
        var owner = Player();
        var other = Player();
        var created = await ReadAsync<ConfigurationDto>(await owner.PostAsJsonAsync("/api/v1/configurations",
            ValidConfiguration with { Name = $"Big-{Guid.NewGuid():N}" }, Json));
        var path = $"/api/v1/configurations/{created.Id}";

        HttpRequestMessage Put(string? version)
        {
            var request = new HttpRequestMessage(HttpMethod.Put, path)
            {
                Content = JsonContent.Create(ValidConfiguration with { Name = created.Name, BoardWidth = 7 }, options: Json)
            };
            if (version != null)
            {
                request.Headers.IfMatch.ParseAdd($"\"{version}\"");
            }

            return request;
        }

        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(path)).StatusCode);
        Assert.DoesNotContain(await ReadAsync<List<ConfigurationDto>>(await other.GetAsync("/api/v1/configurations")),
            c => c.Id == created.Id);
        Assert.Equal(HttpStatusCode.NotFound, (await other.SendAsync(Put(created.Version))).StatusCode);
        Assert.Equal(HttpStatusCode.PreconditionRequired, (await owner.SendAsync(Put(null))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.SendAsync(Put("stale"))).StatusCode);
        var updated = await ReadAsync<ConfigurationDto>(await owner.SendAsync(Put(created.Version)));
        Assert.Equal(7, updated.BoardWidth);

        var invalid = await ProblemAsync(await owner.PostAsJsonAsync("/api/v1/configurations",
            ValidConfiguration with { Name = "Too big grid", GridSizeAndWinCondition = 9 }, Json));
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "VALIDATION_FAILED"), (invalid.Status, invalid.Code));

        await ReadAsync<GameViewDto>(await owner.PostAsJsonAsync("/api/v1/games",
            new CreateGameRequestDto("Uses it", created.Id, EGameMode.PlayerVsPlayer, null, null), Json));
        var deleteUsed = new HttpRequestMessage(HttpMethod.Delete, path);
        deleteUsed.Headers.IfMatch.ParseAdd($"\"{updated.Version}\"");
        Assert.Equal(HttpStatusCode.Conflict, (await owner.SendAsync(deleteUsed)).StatusCode);

        var deleteBuiltIn = new HttpRequestMessage(HttpMethod.Delete,
            $"/api/v1/configurations/{AppDbContext.ClassicalConfigurationId}");
        deleteBuiltIn.Headers.IfMatch.ParseAdd("\"built-in-classical\"");
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.SendAsync(deleteBuiltIn)).StatusCode);
    }

    [Fact]
    public async Task OpenApiDocument_IsAnonymousAndDescribesBearerAndPermissions()
    {
        var document = await factory.CreateClient().GetStringAsync("/openapi/v1.json");

        using var json = JsonDocument.Parse(document);
        var bearer = json.RootElement.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("bearer", bearer.GetProperty("scheme").GetString());
        Assert.True(json.RootElement.GetProperty("paths").TryGetProperty("/api/v1/games/{id}/moves", out _));
        Assert.Contains("Requires permission: games.play", document);
        Assert.DoesNotContain("/GameBoard", document);
    }
}
