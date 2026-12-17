from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="WorkerEnvelopeInput")

_WIRE_NAMES = camel_names(
    "maxFiles",
    "maxSteps",
    "minServedContextTokens",
    "requiredTools",
)


@_attrs_define
class WorkerEnvelopeInput:
    """
    Attributes:
        max_files (int | None | Unset):
        max_steps (int | None | Unset):
        min_served_context_tokens (int | None | Unset):
        required_tools (list[str] | Unset):
    """

    max_files: int | None | Unset = UNSET
    max_steps: int | None | Unset = UNSET
    min_served_context_tokens: int | None | Unset = UNSET
    required_tools: list[str] | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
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

        min_served_context_tokens: int | None | Unset
        if isinstance(self.min_served_context_tokens, Unset):
            min_served_context_tokens = UNSET
        else:
            min_served_context_tokens = self.min_served_context_tokens

        required_tools: list[str] | Unset = UNSET
        if not isinstance(self.required_tools, Unset):
            required_tools = self.required_tools

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if max_files is not UNSET:
            field_dict["maxFiles"] = max_files
        if max_steps is not UNSET:
            field_dict["maxSteps"] = max_steps
        if min_served_context_tokens is not UNSET:
            field_dict["minServedContextTokens"] = min_served_context_tokens
        if required_tools is not UNSET:
            field_dict["requiredTools"] = required_tools

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_max_files(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_files = _parse_max_files(d.pop("maxFiles", UNSET))

        def _parse_max_steps(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_steps = _parse_max_steps(d.pop("maxSteps", UNSET))

        def _parse_min_served_context_tokens(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        min_served_context_tokens = _parse_min_served_context_tokens(d.pop("minServedContextTokens", UNSET))

        required_tools = cast(list[str], d.pop("requiredTools", UNSET))

        worker_envelope_input = cls(
            max_files=max_files,
            max_steps=max_steps,
            min_served_context_tokens=min_served_context_tokens,
            required_tools=required_tools,
        )

        worker_envelope_input.additional_properties = d
        return worker_envelope_input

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
