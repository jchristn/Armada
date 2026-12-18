from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.authority_change import AuthorityChange
    from ..models.organization_refusal import OrganizationRefusal


T = TypeVar("T", bound="MovePreview")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "EmployeeName",
    "Moving",
    "AuthorityLost",
    "Refusals",
    "FromManagerId",
    "FromManagerName",
    "ToManagerId",
    "ToManagerName",
)


@_attrs_define
class MovePreview:
    """
    Attributes:
        employee_id (str):
        employee_name (str):
        moving (int):
        authority_lost (list[AuthorityChange]):
        refusals (list[OrganizationRefusal]):
        from_manager_id (None | str | Unset):
        from_manager_name (None | str | Unset):
        to_manager_id (None | str | Unset):
        to_manager_name (None | str | Unset):
    """

    employee_id: str
    employee_name: str
    moving: int
    authority_lost: list[AuthorityChange]
    refusals: list[OrganizationRefusal]
    from_manager_id: None | str | Unset = UNSET
    from_manager_name: None | str | Unset = UNSET
    to_manager_id: None | str | Unset = UNSET
    to_manager_name: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id = self.employee_id

        employee_name = self.employee_name

        moving = self.moving

        authority_lost = []
        for authority_lost_item_data in self.authority_lost:
            authority_lost_item = authority_lost_item_data.to_dict()
            authority_lost.append(authority_lost_item)

        refusals = []
        for refusals_item_data in self.refusals:
            refusals_item = refusals_item_data.to_dict()
            refusals.append(refusals_item)

        from_manager_id: None | str | Unset
        if isinstance(self.from_manager_id, Unset):
            from_manager_id = UNSET
        else:
            from_manager_id = self.from_manager_id

        from_manager_name: None | str | Unset
        if isinstance(self.from_manager_name, Unset):
            from_manager_name = UNSET
        else:
            from_manager_name = self.from_manager_name

        to_manager_id: None | str | Unset
        if isinstance(self.to_manager_id, Unset):
            to_manager_id = UNSET
        else:
            to_manager_id = self.to_manager_id

        to_manager_name: None | str | Unset
        if isinstance(self.to_manager_name, Unset):
            to_manager_name = UNSET
        else:
            to_manager_name = self.to_manager_name

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "EmployeeName": employee_name,
                "Moving": moving,
                "AuthorityLost": authority_lost,
                "Refusals": refusals,
            }
        )
        if from_manager_id is not UNSET:
            field_dict["FromManagerId"] = from_manager_id
        if from_manager_name is not UNSET:
            field_dict["FromManagerName"] = from_manager_name
        if to_manager_id is not UNSET:
            field_dict["ToManagerId"] = to_manager_id
        if to_manager_name is not UNSET:
            field_dict["ToManagerName"] = to_manager_name

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.authority_change import AuthorityChange  # noqa: PLC0415
        from ..models.organization_refusal import OrganizationRefusal  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        employee_name = d.pop("EmployeeName")

        moving = d.pop("Moving")

        authority_lost = []
        _authority_lost = d.pop("AuthorityLost")
        for authority_lost_item_data in _authority_lost:
            authority_lost_item = AuthorityChange.from_dict(authority_lost_item_data)

            authority_lost.append(authority_lost_item)

        refusals = []
        _refusals = d.pop("Refusals")
        for refusals_item_data in _refusals:
            refusals_item = OrganizationRefusal.from_dict(refusals_item_data)

            refusals.append(refusals_item)

        def _parse_from_manager_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        from_manager_id = _parse_from_manager_id(d.pop("FromManagerId", UNSET))

        def _parse_from_manager_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        from_manager_name = _parse_from_manager_name(d.pop("FromManagerName", UNSET))

        def _parse_to_manager_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        to_manager_id = _parse_to_manager_id(d.pop("ToManagerId", UNSET))

        def _parse_to_manager_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        to_manager_name = _parse_to_manager_name(d.pop("ToManagerName", UNSET))

        move_preview = cls(
            employee_id=employee_id,
            employee_name=employee_name,
            moving=moving,
            authority_lost=authority_lost,
            refusals=refusals,
            from_manager_id=from_manager_id,
            from_manager_name=from_manager_name,
            to_manager_id=to_manager_id,
            to_manager_name=to_manager_name,
        )

        move_preview.additional_properties = d
        return move_preview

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
