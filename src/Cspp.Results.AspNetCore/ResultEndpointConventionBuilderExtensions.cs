using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Cspp.Results.AspNetCore;

/// <summary>
/// Adds <see cref="ResultEndpointFilter" /> to endpoints.
/// </summary>
public static class ResultEndpointConventionBuilderExtensions
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        /// <summary>
        /// Turns a <see cref="Result" /> or a <see cref="Result{T}" /> that a handler returns into a response. Call it
        /// on a route group to cover every endpoint in it.
        /// </summary>
        /// <returns>The builder, for chaining.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="builder" /> is <see langword="null" />.</exception>
        public TBuilder WithResultMapping()
        {
            ArgumentNullException.ThrowIfNull(builder);

            return builder.AddEndpointFilter(new ResultEndpointFilter());
        }
    }
}