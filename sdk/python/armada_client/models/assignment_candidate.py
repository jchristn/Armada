from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="AssignmentCandidate")

_WIRE_NAMES = camel_names(
    "CaptainId",
    "Reason",
    "Eligible",
    "CaptainName",
    "Model",
)


@_attrs_define
class AssignmentCandidate:
    """
    Attributes:
        captain_id (str):
        reason (str):
        eligible (bool):
        captain_name (None | str | Unset):
        model (None | str | Unset):
    """

    captain_id: str
    reason: str
    eligible: bool
    captain_name: None | str | Unset = UNSET
    model: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        captain_id = self.captain_id

        reason = self.reason

        eligible = self.eligible

        captain_name: None | str | Unset
        if isinstance(self.captain_name, Unset):
            captain_name = UNSET
        else:
            captain_name = self.captain_name

        model: None | str | Unset
        if isinstance(self.model, Unset):
            model = UNSET
        else:
            model = self.model

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "CaptainId": captain_id,
                "Reason": reason,
                "Eligible": eligible,
            }
        )
        if captain_name is not UNSET:
            field_dict["CaptainName"] = captain_name
        if model is not UNSET:
            field_dict["Model"] = model

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        captain_id = d.pop("CaptainId")

        reason = d.pop("Reason")

        eligible = d.pop("Eligible")

        def _parse_captain_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_name = _parse_captain_name(d.pop("CaptainName", UNSET))

        def _parse_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model = _parse_model(d.pop("Model", UNSET))

        assignment_candidate = cls(
            captain_id=captain_id,
            reason=reason,
            eligible=eligible,
            captain_name=captain_name,
            model=model,
        )

        assignment_candidate.additional_properties = d
        return assignment_candidate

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
