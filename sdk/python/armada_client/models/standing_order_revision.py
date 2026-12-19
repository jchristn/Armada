from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.standing_order_origin_enum import StandingOrderOriginEnum
from ..models.standing_order_state_enum import StandingOrderStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.standing_order_definition import StandingOrderDefinition


T = TypeVar("T", bound="StandingOrderRevision")

_WIRE_NAMES = camel_names(
    "StandingOrderId",
    "Number",
    "TenantId",
    "Origin",
    "Change",
    "State",
    "Definition",
    "CreatedUtc",
    "UserId",
    "EmployeeId",
    "Reason",
)


@_attrs_define
class StandingOrderRevision:
    """
    Attributes:
        standing_order_id (str):
        number (int):
        tenant_id (str):
        origin (StandingOrderOriginEnum):
        change (str):
        state (StandingOrderStateEnum):
        definition (StandingOrderDefinition):
        created_utc (datetime.datetime):
        user_id (None | str | Unset):
        employee_id (None | str | Unset):
        reason (None | str | Unset):
    """

    standing_order_id: str
    number: int
    tenant_id: str
    origin: StandingOrderOriginEnum
    change: str
    state: StandingOrderStateEnum
    definition: StandingOrderDefinition
    created_utc: datetime.datetime
    user_id: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        standing_order_id = self.standing_order_id

        number = self.number

        tenant_id = self.tenant_id

        origin = self.origin.value

        change = self.change

        state = self.state.value

        definition = self.definition.to_dict()

        created_utc = utc_text(self.created_utc)

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "StandingOrderId": standing_order_id,
                "Number": number,
                "TenantId": tenant_id,
                "Origin": origin,
                "Change": change,
                "State": state,
                "Definition": definition,
                "CreatedUtc": created_utc,
            }
        )
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if reason is not UNSET:
            field_dict["Reason"] = reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.standing_order_definition import StandingOrderDefinition  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        standing_order_id = d.pop("StandingOrderId")

        number = d.pop("Number")

        tenant_id = d.pop("TenantId")

        origin = StandingOrderOriginEnum(d.pop("Origin"))

        change = d.pop("Change")

        state = StandingOrderStateEnum(d.pop("State"))

        definition = StandingOrderDefinition.from_dict(d.pop("Definition"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        standing_order_revision = cls(
            standing_order_id=standing_order_id,
            number=number,
            tenant_id=tenant_id,
            origin=origin,
            change=change,
            state=state,
            definition=definition,
            created_utc=created_utc,
            user_id=user_id,
            employee_id=employee_id,
            reason=reason,
        )

        standing_order_revision.additional_properties = d
        return standing_order_revision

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
