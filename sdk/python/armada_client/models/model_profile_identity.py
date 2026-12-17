from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.context_length_source_enum import ContextLengthSourceEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ModelProfileIdentity")

_WIRE_NAMES = camel_names(
    "Runtime",
    "Provider",
    "Model",
    "ServedContextTokens",
    "ServedContextSource",
)


@_attrs_define
class ModelProfileIdentity:
    """
    Attributes:
        runtime (str):
        provider (None | str | Unset):
        model (None | str | Unset):
        served_context_tokens (int | None | Unset):
        served_context_source (ContextLengthSourceEnum | None | Unset):
    """

    runtime: str
    provider: None | str | Unset = UNSET
    model: None | str | Unset = UNSET
    served_context_tokens: int | None | Unset = UNSET
    served_context_source: ContextLengthSourceEnum | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        runtime = self.runtime

        provider: None | str | Unset
        if isinstance(self.provider, Unset):
            provider = UNSET
        else:
            provider = self.provider

        model: None | str | Unset
        if isinstance(self.model, Unset):
            model = UNSET
        else:
            model = self.model

        served_context_tokens: int | None | Unset
        if isinstance(self.served_context_tokens, Unset):
            served_context_tokens = UNSET
        else:
            served_context_tokens = self.served_context_tokens

        served_context_source: None | str | Unset
        if isinstance(self.served_context_source, Unset):
            served_context_source = UNSET
        elif isinstance(self.served_context_source, ContextLengthSourceEnum):
            served_context_source = self.served_context_source.value
        else:
            served_context_source = self.served_context_source

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Runtime": runtime,
            }
        )
        if provider is not UNSET:
            field_dict["Provider"] = provider
        if model is not UNSET:
            field_dict["Model"] = model
        if served_context_tokens is not UNSET:
            field_dict["ServedContextTokens"] = served_context_tokens
        if served_context_source is not UNSET:
            field_dict["ServedContextSource"] = served_context_source

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        runtime = d.pop("Runtime")

        def _parse_provider(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        provider = _parse_provider(d.pop("Provider", UNSET))

        def _parse_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model = _parse_model(d.pop("Model", UNSET))

        def _parse_served_context_tokens(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        served_context_tokens = _parse_served_context_tokens(d.pop("ServedContextTokens", UNSET))

        def _parse_served_context_source(data: object) -> ContextLengthSourceEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                served_context_source_type_0 = ContextLengthSourceEnum(data)

                return served_context_source_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ContextLengthSourceEnum | None | Unset, data)

        served_context_source = _parse_served_context_source(d.pop("ServedContextSource", UNSET))

        model_profile_identity = cls(
            runtime=runtime,
            provider=provider,
            model=model,
            served_context_tokens=served_context_tokens,
            served_context_source=served_context_source,
        )

        model_profile_identity.additional_properties = d
        return model_profile_identity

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
