from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="SliceLimit")

_WIRE_NAMES = camel_names(
    "Capabilities",
    "Sources",
    "MaxFiles",
    "MaxSteps",
    "MaxContextTokens",
)


@_attrs_define
class SliceLimit:
    """
    Attributes:
        capabilities (list[str]):
        sources (list[str]):
        max_files (int | None | Unset):
        max_steps (int | None | Unset):
        max_context_tokens (int | None | Unset):
    """

    capabilities: list[str]
    sources: list[str]
    max_files: int | None | Unset = UNSET
    max_steps: int | None | Unset = UNSET
    max_context_tokens: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        capabilities = self.capabilities

        sources = self.sources

        max_files: int | None | Unset
        if isinstance(self.max_files, Unset):
            max_files = UNSET
        else:
            max_files = self.max_files

        max_steps: int | None | Unset
        if isinstance(self.max_steps, Unset):
            max_steps = UNSET
        else:
            max_steps = self.max_steps

        max_context_tokens: int | None | Unset
        if isinstance(self.max_context_tokens, Unset):
            max_context_tokens = UNSET
        else:
            max_context_tokens = self.max_context_tokens

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Capabilities": capabilities,
                "Sources": sources,
            }
        )
        if max_files is not UNSET:
            field_dict["MaxFiles"] = max_files
        if max_steps is not UNSET:
            field_dict["MaxSteps"] = max_steps
        if max_context_tokens is not UNSET:
            field_dict["MaxContextTokens"] = max_context_tokens

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        capabilities = cast(list[str], d.pop("Capabilities"))

        sources = cast(list[str], d.pop("Sources"))

        def _parse_max_files(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_files = _parse_max_files(d.pop("MaxFiles", UNSET))

        def _parse_max_steps(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_steps = _parse_max_steps(d.pop("MaxSteps", UNSET))

        def _parse_max_context_tokens(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_context_tokens = _parse_max_context_tokens(d.pop("MaxContextTokens", UNSET))

        slice_limit = cls(
            capabilities=capabilities,
            sources=sources,
            max_files=max_files,
            max_steps=max_steps,
            max_context_tokens=max_context_tokens,
        )

        slice_limit.additional_properties = d
        return slice_limit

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
