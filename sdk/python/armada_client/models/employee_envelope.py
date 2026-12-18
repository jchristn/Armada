from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.captain_tier_enum import CaptainTierEnum
from ..models.duty_enum import DutyEnum
from ..models.envelope_source_enum import EnvelopeSourceEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.captain_target import CaptainTarget


T = TypeVar("T", bound="EmployeeEnvelope")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "Capabilities",
    "Source",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "Duty",
    "Tier",
    "CaptainTarget",
    "MaxFiles",
    "MaxSteps",
    "MaxContextTokens",
    "Reason",
    "SetByUserId",
    "SetByEmployeeId",
)


@_attrs_define
class EmployeeEnvelope:
    """
    Attributes:
        employee_id (str):
        capabilities (list[str]):
        source (EnvelopeSourceEnum):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        duty (DutyEnum | None | Unset):
        tier (CaptainTierEnum | None | Unset):
        captain_target (CaptainTarget | None | Unset):
        max_files (int | None | Unset):
        max_steps (int | None | Unset):
        max_context_tokens (int | None | Unset):
        reason (None | str | Unset):
        set_by_user_id (None | str | Unset):
        set_by_employee_id (None | str | Unset):
    """

    employee_id: str
    capabilities: list[str]
    source: EnvelopeSourceEnum
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    tier: CaptainTierEnum | None | Unset = UNSET
    captain_target: CaptainTarget | None | Unset = UNSET
    max_files: int | None | Unset = UNSET
    max_steps: int | None | Unset = UNSET
    max_context_tokens: int | None | Unset = UNSET
    reason: None | str | Unset = UNSET
    set_by_user_id: None | str | Unset = UNSET
    set_by_employee_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.captain_target import CaptainTarget  # noqa: PLC0415

        employee_id = self.employee_id

        capabilities = self.capabilities

        source = self.source.value

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        tier: None | str | Unset
        if isinstance(self.tier, Unset):
            tier = UNSET
        elif isinstance(self.tier, CaptainTierEnum):
            tier = self.tier.value
        else:
            tier = self.tier

        captain_target: dict[str, Any] | None | Unset
        if isinstance(self.captain_target, Unset):
            captain_target = UNSET
        elif isinstance(self.captain_target, CaptainTarget):
            captain_target = self.captain_target.to_dict()
        else:
            captain_target = self.captain_target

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

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        set_by_user_id: None | str | Unset
        if isinstance(self.set_by_user_id, Unset):
            set_by_user_id = UNSET
        else:
            set_by_user_id = self.set_by_user_id

        set_by_employee_id: None | str | Unset
        if isinstance(self.set_by_employee_id, Unset):
            set_by_employee_id = UNSET
        else:
            set_by_employee_id = self.set_by_employee_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "Capabilities": capabilities,
                "Source": source,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if tier is not UNSET:
            field_dict["Tier"] = tier
        if captain_target is not UNSET:
            field_dict["CaptainTarget"] = captain_target
        if max_files is not UNSET:
            field_dict["MaxFiles"] = max_files
        if max_steps is not UNSET:
            field_dict["MaxSteps"] = max_steps
        if max_context_tokens is not UNSET:
            field_dict["MaxContextTokens"] = max_context_tokens
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if set_by_user_id is not UNSET:
            field_dict["SetByUserId"] = set_by_user_id
        if set_by_employee_id is not UNSET:
            field_dict["SetByEmployeeId"] = set_by_employee_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.captain_target import CaptainTarget  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        capabilities = cast(list[str], d.pop("Capabilities"))

        source = EnvelopeSourceEnum(d.pop("Source"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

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

        def _parse_captain_target(data: object) -> CaptainTarget | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                captain_target_type_0 = CaptainTarget.from_dict(data)

                return captain_target_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTarget | None | Unset, data)

        captain_target = _parse_captain_target(d.pop("CaptainTarget", UNSET))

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

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        def _parse_set_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        set_by_user_id = _parse_set_by_user_id(d.pop("SetByUserId", UNSET))

        def _parse_set_by_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        set_by_employee_id = _parse_set_by_employee_id(d.pop("SetByEmployeeId", UNSET))

        employee_envelope = cls(
            employee_id=employee_id,
            capabilities=capabilities,
            source=source,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            duty=duty,
            tier=tier,
            captain_target=captain_target,
            max_files=max_files,
            max_steps=max_steps,
            max_context_tokens=max_context_tokens,
            reason=reason,
            set_by_user_id=set_by_user_id,
            set_by_employee_id=set_by_employee_id,
        )

        employee_envelope.additional_properties = d
        return employee_envelope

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
