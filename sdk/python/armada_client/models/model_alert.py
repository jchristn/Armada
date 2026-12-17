from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.model_alert_rule_enum import ModelAlertRuleEnum
from ..models.model_alert_status_enum import ModelAlertStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.model_alert_action_record import ModelAlertActionRecord
    from ..models.model_alert_suggested_action import ModelAlertSuggestedAction


T = TypeVar("T", bound="ModelAlert")

_WIRE_NAMES = camel_names(
    "Id",
    "ProfileId",
    "RevisionGroup",
    "EmployeeName",
    "Rule",
    "Status",
    "Title",
    "Detail",
    "CreatedUtc",
    "LastRaisedUtc",
    "LastEvaluatedUtc",
    "Actions",
    "SuggestedActions",
    "LastUpdateUtc",
    "TenantId",
    "Model",
    "EmployeeId",
    "Duty",
    "VesselId",
    "VesselName",
    "Count",
    "Of",
    "Value",
    "Threshold",
    "ResolvedUtc",
    "IgnoredUntilUtc",
)


@_attrs_define
class ModelAlert:
    """
    Attributes:
        id (str):
        profile_id (str):
        revision_group (str):
        employee_name (str):
        rule (ModelAlertRuleEnum):
        status (ModelAlertStatusEnum):
        title (str):
        detail (str):
        created_utc (datetime.datetime):
        last_raised_utc (datetime.datetime):
        last_evaluated_utc (datetime.datetime):
        actions (list[ModelAlertActionRecord]):
        suggested_actions (list[ModelAlertSuggestedAction]):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        model (None | str | Unset):
        employee_id (None | str | Unset):
        duty (DutyEnum | None | Unset):
        vessel_id (None | str | Unset):
        vessel_name (None | str | Unset):
        count (int | None | Unset):
        of (int | None | Unset):
        value (float | None | Unset):
        threshold (float | None | Unset):
        resolved_utc (datetime.datetime | None | Unset):
        ignored_until_utc (datetime.datetime | None | Unset):
    """

    id: str
    profile_id: str
    revision_group: str
    employee_name: str
    rule: ModelAlertRuleEnum
    status: ModelAlertStatusEnum
    title: str
    detail: str
    created_utc: datetime.datetime
    last_raised_utc: datetime.datetime
    last_evaluated_utc: datetime.datetime
    actions: list[ModelAlertActionRecord]
    suggested_actions: list[ModelAlertSuggestedAction]
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    model: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    vessel_name: None | str | Unset = UNSET
    count: int | None | Unset = UNSET
    of: int | None | Unset = UNSET
    value: float | None | Unset = UNSET
    threshold: float | None | Unset = UNSET
    resolved_utc: datetime.datetime | None | Unset = UNSET
    ignored_until_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        profile_id = self.profile_id

        revision_group = self.revision_group

        employee_name = self.employee_name

        rule = self.rule.value

        status = self.status.value

        title = self.title

        detail = self.detail

        created_utc = utc_text(self.created_utc)

        last_raised_utc = utc_text(self.last_raised_utc)

        last_evaluated_utc = utc_text(self.last_evaluated_utc)

        actions = []
        for actions_item_data in self.actions:
            actions_item = actions_item_data.to_dict()
            actions.append(actions_item)

        suggested_actions = []
        for suggested_actions_item_data in self.suggested_actions:
            suggested_actions_item = suggested_actions_item_data.to_dict()
            suggested_actions.append(suggested_actions_item)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        model: None | str | Unset
        if isinstance(self.model, Unset):
            model = UNSET
        else:
            model = self.model

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        vessel_name: None | str | Unset
        if isinstance(self.vessel_name, Unset):
            vessel_name = UNSET
        else:
            vessel_name = self.vessel_name

        count: int | None | Unset
        if isinstance(self.count, Unset):
            count = UNSET
        else:
            count = self.count

        of: int | None | Unset
        if isinstance(self.of, Unset):
            of = UNSET
        else:
            of = self.of

        value: float | None | Unset
        if isinstance(self.value, Unset):
            value = UNSET
        else:
            value = self.value

        threshold: float | None | Unset
        if isinstance(self.threshold, Unset):
            threshold = UNSET
        else:
            threshold = self.threshold

        resolved_utc: None | str | Unset
        if isinstance(self.resolved_utc, Unset):
            resolved_utc = UNSET
        elif isinstance(self.resolved_utc, datetime.datetime):
            resolved_utc = utc_text(self.resolved_utc)
        else:
            resolved_utc = self.resolved_utc

        ignored_until_utc: None | str | Unset
        if isinstance(self.ignored_until_utc, Unset):
            ignored_until_utc = UNSET
        elif isinstance(self.ignored_until_utc, datetime.datetime):
            ignored_until_utc = utc_text(self.ignored_until_utc)
        else:
            ignored_until_utc = self.ignored_until_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "ProfileId": profile_id,
                "RevisionGroup": revision_group,
                "EmployeeName": employee_name,
                "Rule": rule,
                "Status": status,
                "Title": title,
                "Detail": detail,
                "CreatedUtc": created_utc,
                "LastRaisedUtc": last_raised_utc,
                "LastEvaluatedUtc": last_evaluated_utc,
                "Actions": actions,
                "SuggestedActions": suggested_actions,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if model is not UNSET:
            field_dict["Model"] = model
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if vessel_name is not UNSET:
            field_dict["VesselName"] = vessel_name
        if count is not UNSET:
            field_dict["Count"] = count
        if of is not UNSET:
            field_dict["Of"] = of
        if value is not UNSET:
            field_dict["Value"] = value
        if threshold is not UNSET:
            field_dict["Threshold"] = threshold
        if resolved_utc is not UNSET:
            field_dict["ResolvedUtc"] = resolved_utc
        if ignored_until_utc is not UNSET:
            field_dict["IgnoredUntilUtc"] = ignored_until_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.model_alert_action_record import ModelAlertActionRecord  # noqa: PLC0415
        from ..models.model_alert_suggested_action import ModelAlertSuggestedAction  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        profile_id = d.pop("ProfileId")

        revision_group = d.pop("RevisionGroup")

        employee_name = d.pop("EmployeeName")

        rule = ModelAlertRuleEnum(d.pop("Rule"))

        status = ModelAlertStatusEnum(d.pop("Status"))

        title = d.pop("Title")

        detail = d.pop("Detail")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_raised_utc = datetime.datetime.fromisoformat(d.pop("LastRaisedUtc"))

        last_evaluated_utc = datetime.datetime.fromisoformat(d.pop("LastEvaluatedUtc"))

        actions = []
        _actions = d.pop("Actions")
        for actions_item_data in _actions:
            actions_item = ModelAlertActionRecord.from_dict(actions_item_data)

            actions.append(actions_item)

        suggested_actions = []
        _suggested_actions = d.pop("SuggestedActions")
        for suggested_actions_item_data in _suggested_actions:
            suggested_actions_item = ModelAlertSuggestedAction.from_dict(suggested_actions_item_data)

            suggested_actions.append(suggested_actions_item)

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model = _parse_model(d.pop("Model", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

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

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_vessel_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_name = _parse_vessel_name(d.pop("VesselName", UNSET))

        def _parse_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        count = _parse_count(d.pop("Count", UNSET))

        def _parse_of(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        of = _parse_of(d.pop("Of", UNSET))

        def _parse_value(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        value = _parse_value(d.pop("Value", UNSET))

        def _parse_threshold(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        threshold = _parse_threshold(d.pop("Threshold", UNSET))

        def _parse_resolved_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                resolved_utc_type_0 = datetime.datetime.fromisoformat(data)

                return resolved_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        resolved_utc = _parse_resolved_utc(d.pop("ResolvedUtc", UNSET))

        def _parse_ignored_until_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                ignored_until_utc_type_0 = datetime.datetime.fromisoformat(data)

                return ignored_until_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        ignored_until_utc = _parse_ignored_until_utc(d.pop("IgnoredUntilUtc", UNSET))

        model_alert = cls(
            id=id,
            profile_id=profile_id,
            revision_group=revision_group,
            employee_name=employee_name,
            rule=rule,
            status=status,
            title=title,
            detail=detail,
            created_utc=created_utc,
            last_raised_utc=last_raised_utc,
            last_evaluated_utc=last_evaluated_utc,
            actions=actions,
            suggested_actions=suggested_actions,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            model=model,
            employee_id=employee_id,
            duty=duty,
            vessel_id=vessel_id,
            vessel_name=vessel_name,
            count=count,
            of=of,
            value=value,
            threshold=threshold,
            resolved_utc=resolved_utc,
            ignored_until_utc=ignored_until_utc,
        )

        model_alert.additional_properties = d
        return model_alert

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
