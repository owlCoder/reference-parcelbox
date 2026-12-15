using ParcelBox.Application.Common.Results;
using ParcelBox.Application.DTOs.External;
using ParcelBox.Application.Enums;
using ParcelBox.Application.Interfaces.External;

namespace ParcelBox.Application.Tests.TestDoubles;

internal sealed class MessageGatewayFake : IMessageGateway
{
    public MessageGatewayError Error { get; set; }
    public OutboundMessageDto? LastMessage { get; private set; }
    public List<OutboundMessageDto> Messages { get; } = [];

    public Task<Result<MessageGatewayError>> SendAsync(OutboundMessageDto message, CancellationToken cancellationToken)
    {
        LastMessage = message;
        Messages.Add(message);

        var result = Error == MessageGatewayError.None
            ? Result<MessageGatewayError>.Success()
            : Result<MessageGatewayError>.Failure(Error);

        return Task.FromResult(result);
    }
}
