from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.failure_cause_enum import FailureCauseEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.failure_cause_rule_match_input import FailureCauseRuleMatchInput


T = TypeVar("T", bound="FailureCauseRuleInput")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "Name",
    "Description",
    "Priority",
    "Enabled",
    "IsBuiltIn",
    "Match",
    "Cause",
    "CreatedByUserId",
    "CreatedUtc",
    "LastUpdateUtc",
)


@_attrs_define
class FailureCauseRuleInput:
    """
    Attributes:
        id (str | Unset):
        tenant_id (None | str | Unset):
        name (str | Unset):
        description (None | str | Unset):
        priority (int | Unset):
        enabled (bool | Unset):
        is_built_in (bool | Unset):
        match (FailureCauseRuleMatchInput | Unset):
        cause (FailureCauseEnum | Unset):
        created_by_user_id (None | str | Unset):
        created_utc (datetime.datetime | Unset):
        last_update_utc (datetime.datetime | Unset):
    """

    id: str | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    name: str | Unset = UNSET
    description: None | str | Unset = UNSET
    priority: int | Unset = UNSET
    enabled: bool | Unset = UNSET
    is_built_in: bool | Unset = UNSET
    match: FailureCauseRuleMatchInput | Unset = UNSET
    cause: FailureCauseEnum | Unset = UNSET
    created_by_user_id: None | str | Unset = UNSET
    created_utc: datetime.datetime | Unset = UNSET
    last_update_utc: datetime.datetime | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        name = self.name

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        priority = self.priority

        enabled = self.enabled

        is_built_in = self.is_built_in

        match: dict[str, Any] | Unset = UNSET
        if not isinstance(self.match, Unset):
            match = self.match.to_dict()

        cause: str | Unset = UNSET
        if not isinstance(self.cause, Unset):
            cause = self.cause.value

        created_by_user_id: None | str | Unset
        if isinstance(self.created_by_user_id, Unset):
            created_by_user_id = UNSET
        else:
            created_by_user_id = self.created_by_user_id

        created_utc: str | Unset = UNSET
        if not isinstance(self.created_utc, Unset):
            created_utc = utc_text(self.created_utc)

        last_update_utc: str | Unset = UNSET
        if not isinstance(self.last_update_utc, Unset):
            last_update_utc = utc_text(self.last_update_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if id is not UNSET:
            field_dict["Id"] = id
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if name is not UNSET:
            field_dict["Name"] = name
        if description is not UNSET:
            field_dict["Description"] = description
        if priority is not UNSET:
            field_dict["Priority"] = priority
        if enabled is not UNSET:
            field_dict["Enabled"] = enabled
        if is_built_in is not UNSET:
            field_dict["IsBuiltIn"] = is_built_in
        if match is not UNSET:
            field_dict["Match"] = match
        if cause is not UNSET:
            field_dict["Cause"] = cause
        if created_by_user_id is not UNSET:
            field_dict["CreatedByUserId"] = created_by_user_id
        if created_utc is not UNSET:
            field_dict["CreatedUtc"] = created_utc
        if last_update_utc is not UNSET:
            field_dict["LastUpdateUtc"] = last_update_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.failure_cause_rule_match_input import FailureCauseRuleMatchInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id", UNSET)

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        name = d.pop("Name", UNSET)

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        priority = d.pop("Priority", UNSET)

        enabled = d.pop("Enabled", UNSET)

        is_built_in = d.pop("IsBuiltIn", UNSET)

        _match = d.pop("Match", UNSET)
        match: FailureCauseRuleMatchInput | Unset
        if isinstance(_match, Unset):
            match = UNSET
        else:
            match = FailureCauseRuleMatchInput.from_dict(_match)

        _cause = d.pop("Cause", UNSET)
        cause: FailureCauseEnum | Unset
        if isinstance(_cause, Unset):
            cause = UNSET
        else:
            cause = FailureCauseEnum(_cause)

        def _parse_created_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        created_by_user_id = _parse_created_by_user_id(d.pop("CreatedByUserId", UNSET))

        _created_utc = d.pop("CreatedUtc", UNSET)
        created_utc: datetime.datetime | Unset
        if isinstance(_created_utc, Unset):
            created_utc = UNSET
        else:
            created_utc = datetime.datetime.fromisoformat(_created_utc)

        _last_update_utc = d.pop("LastUpdateUtc", UNSET)
        last_update_utc: datetime.datetime | Unset
        if isinstance(_last_update_utc, Unset):
            last_update_utc = UNSET
        else:
            last_update_utc = datetime.datetime.fromisoformat(_last_update_utc)

        failure_cause_rule_input = cls(
            id=id,
            tenant_id=tenant_id,
            name=name,
            description=description,
            priority=priority,
            enabled=enabled,
            is_built_in=is_built_in,
            match=match,
            cause=cause,
            created_by_user_id=created_by_user_id,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
        )

        failure_cause_rule_input.additional_properties = d
        return failure_cause_rule_input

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
