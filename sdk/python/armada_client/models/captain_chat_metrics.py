from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="CaptainChatMetrics")

_WIRE_NAMES = camel_names(
    "TimeToFirstTokenMs",
    "StreamingMs",
    "TotalMs",
    "PromptTokens",
    "CompletionTokens",
    "TotalTokens",
    "TokensPerSecond",
    "TimeToFirstTextMs",
    "CachedTokens",
    "CostUsd",
    "TokensEstimated",
    "ToolCallCount",
    "ToolTimeMs",
)


@_attrs_define
class CaptainChatMetrics:
    """
    Attributes:
        time_to_first_token_ms (float | None | Unset):
        streaming_ms (float | None | Unset):
        total_ms (float | None | Unset):
        prompt_tokens (int | None | Unset):
        completion_tokens (int | None | Unset):
        total_tokens (int | None | Unset):
        tokens_per_second (float | None | Unset):
        time_to_first_text_ms (float | None | Unset):
        cached_tokens (int | None | Unset):
        cost_usd (float | None | Unset):
        tokens_estimated (bool | None | Unset):
        tool_call_count (int | None | Unset):
        tool_time_ms (float | None | Unset):
    """

    time_to_first_token_ms: float | None | Unset = UNSET
    streaming_ms: float | None | Unset = UNSET
    total_ms: float | None | Unset = UNSET
    prompt_tokens: int | None | Unset = UNSET
    completion_tokens: int | None | Unset = UNSET
    total_tokens: int | None | Unset = UNSET
    tokens_per_second: float | None | Unset = UNSET
    time_to_first_text_ms: float | None | Unset = UNSET
    cached_tokens: int | None | Unset = UNSET
    cost_usd: float | None | Unset = UNSET
    tokens_estimated: bool | None | Unset = UNSET
    tool_call_count: int | None | Unset = UNSET
    tool_time_ms: float | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        time_to_first_token_ms: float | None | Unset
        if isinstance(self.time_to_first_token_ms, Unset):
            time_to_first_token_ms = UNSET
        else:
            time_to_first_token_ms = self.time_to_first_token_ms

        streaming_ms: float | None | Unset
        if isinstance(self.streaming_ms, Unset):
            streaming_ms = UNSET
        else:
            streaming_ms = self.streaming_ms

        total_ms: float | None | Unset
        if isinstance(self.total_ms, Unset):
            total_ms = UNSET
        else:
            total_ms = self.total_ms

        prompt_tokens: int | None | Unset
        if isinstance(self.prompt_tokens, Unset):
            prompt_tokens = UNSET
        else:
            prompt_tokens = self.prompt_tokens

        completion_tokens: int | None | Unset
        if isinstance(self.completion_tokens, Unset):
            completion_tokens = UNSET
        else:
            completion_tokens = self.completion_tokens

        total_tokens: int | None | Unset
        if isinstance(self.total_tokens, Unset):
            total_tokens = UNSET
        else:
            total_tokens = self.total_tokens

        tokens_per_second: float | None | Unset
        if isinstance(self.tokens_per_second, Unset):
            tokens_per_second = UNSET
        else:
            tokens_per_second = self.tokens_per_second

        time_to_first_text_ms: float | None | Unset
        if isinstance(self.time_to_first_text_ms, Unset):
            time_to_first_text_ms = UNSET
        else:
            time_to_first_text_ms = self.time_to_first_text_ms

        cached_tokens: int | None | Unset
        if isinstance(self.cached_tokens, Unset):
            cached_tokens = UNSET
        else:
            cached_tokens = self.cached_tokens

        cost_usd: float | None | Unset
        if isinstance(self.cost_usd, Unset):
            cost_usd = UNSET
        else:
            cost_usd = self.cost_usd

        tokens_estimated: bool | None | Unset
        if isinstance(self.tokens_estimated, Unset):
            tokens_estimated = UNSET
        else:
            tokens_estimated = self.tokens_estimated

        tool_call_count: int | None | Unset
        if isinstance(self.tool_call_count, Unset):
            tool_call_count = UNSET
        else:
            tool_call_count = self.tool_call_count

        tool_time_ms: float | None | Unset
        if isinstance(self.tool_time_ms, Unset):
            tool_time_ms = UNSET
        else:
            tool_time_ms = self.tool_time_ms

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if time_to_first_token_ms is not UNSET:
            field_dict["TimeToFirstTokenMs"] = time_to_first_token_ms
        if streaming_ms is not UNSET:
            field_dict["StreamingMs"] = streaming_ms
        if total_ms is not UNSET:
            field_dict["TotalMs"] = total_ms
        if prompt_tokens is not UNSET:
            field_dict["PromptTokens"] = prompt_tokens
        if completion_tokens is not UNSET:
            field_dict["CompletionTokens"] = completion_tokens
        if total_tokens is not UNSET:
            field_dict["TotalTokens"] = total_tokens
        if tokens_per_second is not UNSET:
            field_dict["TokensPerSecond"] = tokens_per_second
        if time_to_first_text_ms is not UNSET:
            field_dict["TimeToFirstTextMs"] = time_to_first_text_ms
        if cached_tokens is not UNSET:
            field_dict["CachedTokens"] = cached_tokens
        if cost_usd is not UNSET:
            field_dict["CostUsd"] = cost_usd
        if tokens_estimated is not UNSET:
            field_dict["TokensEstimated"] = tokens_estimated
        if tool_call_count is not UNSET:
            field_dict["ToolCallCount"] = tool_call_count
        if tool_time_ms is not UNSET:
            field_dict["ToolTimeMs"] = tool_time_ms

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_time_to_first_token_ms(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        time_to_first_token_ms = _parse_time_to_first_token_ms(d.pop("TimeToFirstTokenMs", UNSET))

        def _parse_streaming_ms(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        streaming_ms = _parse_streaming_ms(d.pop("StreamingMs", UNSET))

        def _parse_total_ms(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        total_ms = _parse_total_ms(d.pop("TotalMs", UNSET))

        def _parse_prompt_tokens(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        prompt_tokens = _parse_prompt_tokens(d.pop("PromptTokens", UNSET))

        def _parse_completion_tokens(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        completion_tokens = _parse_completion_tokens(d.pop("CompletionTokens", UNSET))

        def _parse_total_tokens(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        total_tokens = _parse_total_tokens(d.pop("TotalTokens", UNSET))

        def _parse_tokens_per_second(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        tokens_per_second = _parse_tokens_per_second(d.pop("TokensPerSecond", UNSET))

        def _parse_time_to_first_text_ms(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        time_to_first_text_ms = _parse_time_to_first_text_ms(d.pop("TimeToFirstTextMs", UNSET))

        def _parse_cached_tokens(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        cached_tokens = _parse_cached_tokens(d.pop("CachedTokens", UNSET))

        def _parse_cost_usd(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        cost_usd = _parse_cost_usd(d.pop("CostUsd", UNSET))

        def _parse_tokens_estimated(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        tokens_estimated = _parse_tokens_estimated(d.pop("TokensEstimated", UNSET))

        def _parse_tool_call_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        tool_call_count = _parse_tool_call_count(d.pop("ToolCallCount", UNSET))

        def _parse_tool_time_ms(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        tool_time_ms = _parse_tool_time_ms(d.pop("ToolTimeMs", UNSET))

        captain_chat_metrics = cls(
            time_to_first_token_ms=time_to_first_token_ms,
            streaming_ms=streaming_ms,
            total_ms=total_ms,
            prompt_tokens=prompt_tokens,
            completion_tokens=completion_tokens,
            total_tokens=total_tokens,
            tokens_per_second=tokens_per_second,
            time_to_first_text_ms=time_to_first_text_ms,
            cached_tokens=cached_tokens,
            cost_usd=cost_usd,
            tokens_estimated=tokens_estimated,
            tool_call_count=tool_call_count,
            tool_time_ms=tool_time_ms,
        )

        captain_chat_metrics.additional_properties = d
        return captain_chat_metrics

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
