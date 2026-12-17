from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="TokenUsageSyntheticRecord")

_WIRE_NAMES = camel_names(
    "Model",
    "Runtime",
    "CreatedUtc",
    "InputTokens",
    "OutputTokens",
    "CachedTokens",
)


@_attrs_define
class TokenUsageSyntheticRecord:
    """
    Attributes:
        model (str | Unset):
        runtime (None | str | Unset):
        created_utc (datetime.datetime | Unset):
        input_tokens (int | Unset):
        output_tokens (int | Unset):
        cached_tokens (int | Unset):
    """

    model: str | Unset = UNSET
    runtime: None | str | Unset = UNSET
    created_utc: datetime.datetime | Unset = UNSET
    input_tokens: int | Unset = UNSET
    output_tokens: int | Unset = UNSET
    cached_tokens: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        model = self.model

        runtime: None | str | Unset
        if isinstance(self.runtime, Unset):
            runtime = UNSET
        else:
            runtime = self.runtime

        created_utc: str | Unset = UNSET
        if not isinstance(self.created_utc, Unset):
            created_utc = utc_text(self.created_utc)

        input_tokens = self.input_tokens

        output_tokens = self.output_tokens

        cached_tokens = self.cached_tokens

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if model is not UNSET:
            field_dict["Model"] = model
        if runtime is not UNSET:
            field_dict["Runtime"] = runtime
        if created_utc is not UNSET:
            field_dict["CreatedUtc"] = created_utc
        if input_tokens is not UNSET:
            field_dict["InputTokens"] = input_tokens
        if output_tokens is not UNSET:
            field_dict["OutputTokens"] = output_tokens
        if cached_tokens is not UNSET:
            field_dict["CachedTokens"] = cached_tokens

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        model = d.pop("Model", UNSET)

        def _parse_runtime(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        runtime = _parse_runtime(d.pop("Runtime", UNSET))

        _created_utc = d.pop("CreatedUtc", UNSET)
        created_utc: datetime.datetime | Unset
        if isinstance(_created_utc, Unset):
            created_utc = UNSET
        else:
            created_utc = datetime.datetime.fromisoformat(_created_utc)

        input_tokens = d.pop("InputTokens", UNSET)

        output_tokens = d.pop("OutputTokens", UNSET)

        cached_tokens = d.pop("CachedTokens", UNSET)

        token_usage_synthetic_record = cls(
            model=model,
            runtime=runtime,
            created_utc=created_utc,
            input_tokens=input_tokens,
            output_tokens=output_tokens,
            cached_tokens=cached_tokens,
        )

        token_usage_synthetic_record.additional_properties = d
        return token_usage_synthetic_record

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
