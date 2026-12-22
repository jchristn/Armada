from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ProposalAnswerRequest")

_WIRE_NAMES = camel_names(
    "Reason",
    "ArgumentsBasis",
)


@_attrs_define
class ProposalAnswerRequest:
    """
    Attributes:
        reason (None | str | Unset):
        arguments_basis (None | str | Unset):
    """

    reason: None | str | Unset = UNSET
    arguments_basis: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        arguments_basis: None | str | Unset
        if isinstance(self.arguments_basis, Unset):
            arguments_basis = UNSET
        else:
            arguments_basis = self.arguments_basis

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if arguments_basis is not UNSET:
            field_dict["ArgumentsBasis"] = arguments_basis

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        def _parse_arguments_basis(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        arguments_basis = _parse_arguments_basis(d.pop("ArgumentsBasis", UNSET))

        proposal_answer_request = cls(
            reason=reason,
            arguments_basis=arguments_basis,
        )

        proposal_answer_request.additional_properties = d
        return proposal_answer_request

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
