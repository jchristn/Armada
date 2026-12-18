from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RetuneEvidenceCheck")

_WIRE_NAMES = camel_names(
    "Id",
    "Kind",
    "Found",
    "ConcernsEmployee",
    "Recurred",
    "Detail",
)


@_attrs_define
class RetuneEvidenceCheck:
    """
    Attributes:
        id (str):
        kind (str):
        found (bool):
        concerns_employee (bool):
        recurred (bool | None | Unset):
        detail (None | str | Unset):
    """

    id: str
    kind: str
    found: bool
    concerns_employee: bool
    recurred: bool | None | Unset = UNSET
    detail: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        kind = self.kind

        found = self.found

        concerns_employee = self.concerns_employee

        recurred: bool | None | Unset
        if isinstance(self.recurred, Unset):
            recurred = UNSET
        else:
            recurred = self.recurred

        detail: None | str | Unset
        if isinstance(self.detail, Unset):
            detail = UNSET
        else:
            detail = self.detail

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Kind": kind,
                "Found": found,
                "ConcernsEmployee": concerns_employee,
            }
        )
        if recurred is not UNSET:
            field_dict["Recurred"] = recurred
        if detail is not UNSET:
            field_dict["Detail"] = detail

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        kind = d.pop("Kind")

        found = d.pop("Found")

        concerns_employee = d.pop("ConcernsEmployee")

        def _parse_recurred(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        recurred = _parse_recurred(d.pop("Recurred", UNSET))

        def _parse_detail(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        detail = _parse_detail(d.pop("Detail", UNSET))

        retune_evidence_check = cls(
            id=id,
            kind=kind,
            found=found,
            concerns_employee=concerns_employee,
            recurred=recurred,
            detail=detail,
        )

        retune_evidence_check.additional_properties = d
        return retune_evidence_check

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
