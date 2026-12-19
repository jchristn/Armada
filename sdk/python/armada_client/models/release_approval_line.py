from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.release_approval_line_kind_enum import ReleaseApprovalLineKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ReleaseApprovalLine")

_WIRE_NAMES = camel_names(
    "ApprovalId",
    "Ordinal",
    "Kind",
    "Label",
    "Detail",
    "Reference",
)


@_attrs_define
class ReleaseApprovalLine:
    """
    Attributes:
        approval_id (str):
        ordinal (int):
        kind (ReleaseApprovalLineKindEnum):
        label (str):
        detail (None | str | Unset):
        reference (None | str | Unset):
    """

    approval_id: str
    ordinal: int
    kind: ReleaseApprovalLineKindEnum
    label: str
    detail: None | str | Unset = UNSET
    reference: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        approval_id = self.approval_id

        ordinal = self.ordinal

        kind = self.kind.value

        label = self.label

        detail: None | str | Unset
        if isinstance(self.detail, Unset):
            detail = UNSET
        else:
            detail = self.detail

        reference: None | str | Unset
        if isinstance(self.reference, Unset):
            reference = UNSET
        else:
            reference = self.reference

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ApprovalId": approval_id,
                "Ordinal": ordinal,
                "Kind": kind,
                "Label": label,
            }
        )
        if detail is not UNSET:
            field_dict["Detail"] = detail
        if reference is not UNSET:
            field_dict["Reference"] = reference

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        approval_id = d.pop("ApprovalId")

        ordinal = d.pop("Ordinal")

        kind = ReleaseApprovalLineKindEnum(d.pop("Kind"))

        label = d.pop("Label")

        def _parse_detail(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        detail = _parse_detail(d.pop("Detail", UNSET))

        def _parse_reference(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reference = _parse_reference(d.pop("Reference", UNSET))

        release_approval_line = cls(
            approval_id=approval_id,
            ordinal=ordinal,
            kind=kind,
            label=label,
            detail=detail,
            reference=reference,
        )

        release_approval_line.additional_properties = d
        return release_approval_line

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
