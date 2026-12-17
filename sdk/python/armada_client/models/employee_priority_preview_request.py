from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.captain_tier_enum import CaptainTierEnum
from ..models.duty_enum import DutyEnum
from ..models.employee_priority_availability_enum import EmployeePriorityAvailabilityEnum
from ..models.employee_priority_exhaustion_enum import EmployeePriorityExhaustionEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.employee_captain_priority_input import EmployeeCaptainPriorityInput


T = TypeVar("T", bound="EmployeePriorityPreviewRequest")

_WIRE_NAMES = camel_names(
    "TenantId",
    "Employee",
    "Duty",
    "CaptainPriorities",
    "PriorityAvailability",
    "PriorityExhaustion",
    "VesselId",
    "Tier",
)


@_attrs_define
class EmployeePriorityPreviewRequest:
    """
    Attributes:
        tenant_id (None | str | Unset):
        employee (None | str | Unset):
        duty (DutyEnum | None | Unset):
        captain_priorities (list[EmployeeCaptainPriorityInput] | None | Unset):
        priority_availability (EmployeePriorityAvailabilityEnum | None | Unset):
        priority_exhaustion (EmployeePriorityExhaustionEnum | None | Unset):
        vessel_id (None | str | Unset):
        tier (CaptainTierEnum | None | Unset):
    """

    tenant_id: None | str | Unset = UNSET
    employee: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    captain_priorities: list[EmployeeCaptainPriorityInput] | None | Unset = UNSET
    priority_availability: EmployeePriorityAvailabilityEnum | None | Unset = UNSET
    priority_exhaustion: EmployeePriorityExhaustionEnum | None | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    tier: CaptainTierEnum | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        employee: None | str | Unset
        if isinstance(self.employee, Unset):
            employee = UNSET
        else:
            employee = self.employee

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        captain_priorities: list[dict[str, Any]] | None | Unset
        if isinstance(self.captain_priorities, Unset):
            captain_priorities = UNSET
        elif isinstance(self.captain_priorities, list):
            captain_priorities = []
            for captain_priorities_type_0_item_data in self.captain_priorities:
                captain_priorities_type_0_item = captain_priorities_type_0_item_data.to_dict()
                captain_priorities.append(captain_priorities_type_0_item)

        else:
            captain_priorities = self.captain_priorities

        priority_availability: None | str | Unset
        if isinstance(self.priority_availability, Unset):
            priority_availability = UNSET
        elif isinstance(self.priority_availability, EmployeePriorityAvailabilityEnum):
            priority_availability = self.priority_availability.value
        else:
            priority_availability = self.priority_availability

        priority_exhaustion: None | str | Unset
        if isinstance(self.priority_exhaustion, Unset):
            priority_exhaustion = UNSET
        elif isinstance(self.priority_exhaustion, EmployeePriorityExhaustionEnum):
            priority_exhaustion = self.priority_exhaustion.value
        else:
            priority_exhaustion = self.priority_exhaustion

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        tier: None | str | Unset
        if isinstance(self.tier, Unset):
            tier = UNSET
        elif isinstance(self.tier, CaptainTierEnum):
            tier = self.tier.value
        else:
            tier = self.tier

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if employee is not UNSET:
            field_dict["Employee"] = employee
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if captain_priorities is not UNSET:
            field_dict["CaptainPriorities"] = captain_priorities
        if priority_availability is not UNSET:
            field_dict["PriorityAvailability"] = priority_availability
        if priority_exhaustion is not UNSET:
            field_dict["PriorityExhaustion"] = priority_exhaustion
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if tier is not UNSET:
            field_dict["Tier"] = tier

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.employee_captain_priority_input import EmployeeCaptainPriorityInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_employee(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee = _parse_employee(d.pop("Employee", UNSET))

        def _parse_duty(data: object) -> DutyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                duty_type_0 = DutyEnum(data)

                return duty_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DutyEnum | None | Unset, data)

        duty = _parse_duty(d.pop("Duty", UNSET))

        def _parse_captain_priorities(data: object) -> list[EmployeeCaptainPriorityInput] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                captain_priorities_type_0 = []
                _captain_priorities_type_0 = data
                for captain_priorities_type_0_item_data in _captain_priorities_type_0:
                    captain_priorities_type_0_item = EmployeeCaptainPriorityInput.from_dict(
                        captain_priorities_type_0_item_data
                    )

                    captain_priorities_type_0.append(captain_priorities_type_0_item)

                return captain_priorities_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[EmployeeCaptainPriorityInput] | None | Unset, data)

        captain_priorities = _parse_captain_priorities(d.pop("CaptainPriorities", UNSET))

        def _parse_priority_availability(data: object) -> EmployeePriorityAvailabilityEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                priority_availability_type_0 = EmployeePriorityAvailabilityEnum(data)

                return priority_availability_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(EmployeePriorityAvailabilityEnum | None | Unset, data)

        priority_availability = _parse_priority_availability(d.pop("PriorityAvailability", UNSET))

        def _parse_priority_exhaustion(data: object) -> EmployeePriorityExhaustionEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                priority_exhaustion_type_0 = EmployeePriorityExhaustionEnum(data)

                return priority_exhaustion_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(EmployeePriorityExhaustionEnum | None | Unset, data)

        priority_exhaustion = _parse_priority_exhaustion(d.pop("PriorityExhaustion", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_tier(data: object) -> CaptainTierEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                tier_type_0 = CaptainTierEnum(data)

                return tier_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTierEnum | None | Unset, data)

        tier = _parse_tier(d.pop("Tier", UNSET))

        employee_priority_preview_request = cls(
            tenant_id=tenant_id,
            employee=employee,
            duty=duty,
            captain_priorities=captain_priorities,
            priority_availability=priority_availability,
            priority_exhaustion=priority_exhaustion,
            vessel_id=vessel_id,
            tier=tier,
        )

        employee_priority_preview_request.additional_properties = d
        return employee_priority_preview_request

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
