from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.authority_kind_enum import AuthorityKindEnum
from ..models.duty_enum import DutyEnum
from ..models.trigger_fire_outcome_enum import TriggerFireOutcomeEnum
from ..models.trigger_intake_action_enum import TriggerIntakeActionEnum
from ..models.trigger_kind_enum import TriggerKindEnum
from ..models.trigger_target_kind_enum import TriggerTargetKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.trigger_label_mapping import TriggerLabelMapping


T = TypeVar("T", bound="Trigger")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "Name",
    "Kind",
    "Enabled",
    "TargetKind",
    "EmployeeId",
    "AuthorityKinds",
    "EventTypes",
    "LabelMappings",
    "HasSigningSecret",
    "RatePerMinute",
    "CreatedUtc",
    "LastUpdateUtc",
    "StandingOrderId",
    "PipelineId",
    "WorkEmployeeId",
    "WorkDuty",
    "VesselId",
    "IntakeAction",
    "Filter",
    "ChatLinkId",
    "ChatSender",
    "SecretId",
    "WebhookPath",
    "CreatedByUserId",
    "UpdatedByUserId",
    "LastFiredUtc",
    "LastOutcome",
)


@_attrs_define
class Trigger:
    """
    Attributes:
        id (str):
        tenant_id (str):
        name (str):
        kind (TriggerKindEnum):
        enabled (bool):
        target_kind (TriggerTargetKindEnum):
        employee_id (str):
        authority_kinds (list[AuthorityKindEnum]):
        event_types (list[str]):
        label_mappings (list[TriggerLabelMapping]):
        has_signing_secret (bool):
        rate_per_minute (int):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        standing_order_id (None | str | Unset):
        pipeline_id (None | str | Unset):
        work_employee_id (None | str | Unset):
        work_duty (DutyEnum | None | Unset):
        vessel_id (None | str | Unset):
        intake_action (None | TriggerIntakeActionEnum | Unset):
        filter_ (None | str | Unset):
        chat_link_id (None | str | Unset):
        chat_sender (None | str | Unset):
        secret_id (None | str | Unset):
        webhook_path (None | str | Unset):
        created_by_user_id (None | str | Unset):
        updated_by_user_id (None | str | Unset):
        last_fired_utc (datetime.datetime | None | Unset):
        last_outcome (None | TriggerFireOutcomeEnum | Unset):
    """

    id: str
    tenant_id: str
    name: str
    kind: TriggerKindEnum
    enabled: bool
    target_kind: TriggerTargetKindEnum
    employee_id: str
    authority_kinds: list[AuthorityKindEnum]
    event_types: list[str]
    label_mappings: list[TriggerLabelMapping]
    has_signing_secret: bool
    rate_per_minute: int
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    standing_order_id: None | str | Unset = UNSET
    pipeline_id: None | str | Unset = UNSET
    work_employee_id: None | str | Unset = UNSET
    work_duty: DutyEnum | None | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    intake_action: None | TriggerIntakeActionEnum | Unset = UNSET
    filter_: None | str | Unset = UNSET
    chat_link_id: None | str | Unset = UNSET
    chat_sender: None | str | Unset = UNSET
    secret_id: None | str | Unset = UNSET
    webhook_path: None | str | Unset = UNSET
    created_by_user_id: None | str | Unset = UNSET
    updated_by_user_id: None | str | Unset = UNSET
    last_fired_utc: datetime.datetime | None | Unset = UNSET
    last_outcome: None | TriggerFireOutcomeEnum | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        name = self.name

        kind = self.kind.value

        enabled = self.enabled

        target_kind = self.target_kind.value

        employee_id = self.employee_id

        authority_kinds = []
        for authority_kinds_item_data in self.authority_kinds:
            authority_kinds_item = authority_kinds_item_data.value
            authority_kinds.append(authority_kinds_item)

        event_types = self.event_types

        label_mappings = []
        for label_mappings_item_data in self.label_mappings:
            label_mappings_item = label_mappings_item_data.to_dict()
            label_mappings.append(label_mappings_item)

        has_signing_secret = self.has_signing_secret

        rate_per_minute = self.rate_per_minute

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        standing_order_id: None | str | Unset
        if isinstance(self.standing_order_id, Unset):
            standing_order_id = UNSET
        else:
            standing_order_id = self.standing_order_id

        pipeline_id: None | str | Unset
        if isinstance(self.pipeline_id, Unset):
            pipeline_id = UNSET
        else:
            pipeline_id = self.pipeline_id

        work_employee_id: None | str | Unset
        if isinstance(self.work_employee_id, Unset):
            work_employee_id = UNSET
        else:
            work_employee_id = self.work_employee_id

        work_duty: None | str | Unset
        if isinstance(self.work_duty, Unset):
            work_duty = UNSET
        elif isinstance(self.work_duty, DutyEnum):
            work_duty = self.work_duty.value
        else:
            work_duty = self.work_duty

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        intake_action: None | str | Unset
        if isinstance(self.intake_action, Unset):
            intake_action = UNSET
        elif isinstance(self.intake_action, TriggerIntakeActionEnum):
            intake_action = self.intake_action.value
        else:
            intake_action = self.intake_action

        filter_: None | str | Unset
        if isinstance(self.filter_, Unset):
            filter_ = UNSET
        else:
            filter_ = self.filter_

        chat_link_id: None | str | Unset
        if isinstance(self.chat_link_id, Unset):
            chat_link_id = UNSET
        else:
            chat_link_id = self.chat_link_id

        chat_sender: None | str | Unset
        if isinstance(self.chat_sender, Unset):
            chat_sender = UNSET
        else:
            chat_sender = self.chat_sender

        secret_id: None | str | Unset
        if isinstance(self.secret_id, Unset):
            secret_id = UNSET
        else:
            secret_id = self.secret_id

        webhook_path: None | str | Unset
        if isinstance(self.webhook_path, Unset):
            webhook_path = UNSET
        else:
            webhook_path = self.webhook_path

        created_by_user_id: None | str | Unset
        if isinstance(self.created_by_user_id, Unset):
            created_by_user_id = UNSET
        else:
            created_by_user_id = self.created_by_user_id

        updated_by_user_id: None | str | Unset
        if isinstance(self.updated_by_user_id, Unset):
            updated_by_user_id = UNSET
        else:
            updated_by_user_id = self.updated_by_user_id

        last_fired_utc: None | str | Unset
        if isinstance(self.last_fired_utc, Unset):
            last_fired_utc = UNSET
        elif isinstance(self.last_fired_utc, datetime.datetime):
            last_fired_utc = utc_text(self.last_fired_utc)
        else:
            last_fired_utc = self.last_fired_utc

        last_outcome: None | str | Unset
        if isinstance(self.last_outcome, Unset):
            last_outcome = UNSET
        elif isinstance(self.last_outcome, TriggerFireOutcomeEnum):
            last_outcome = self.last_outcome.value
        else:
            last_outcome = self.last_outcome

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "Name": name,
                "Kind": kind,
                "Enabled": enabled,
                "TargetKind": target_kind,
                "EmployeeId": employee_id,
                "AuthorityKinds": authority_kinds,
                "EventTypes": event_types,
                "LabelMappings": label_mappings,
                "HasSigningSecret": has_signing_secret,
                "RatePerMinute": rate_per_minute,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if standing_order_id is not UNSET:
            field_dict["StandingOrderId"] = standing_order_id
        if pipeline_id is not UNSET:
            field_dict["PipelineId"] = pipeline_id
        if work_employee_id is not UNSET:
            field_dict["WorkEmployeeId"] = work_employee_id
        if work_duty is not UNSET:
            field_dict["WorkDuty"] = work_duty
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if intake_action is not UNSET:
            field_dict["IntakeAction"] = intake_action
        if filter_ is not UNSET:
            field_dict["Filter"] = filter_
        if chat_link_id is not UNSET:
            field_dict["ChatLinkId"] = chat_link_id
        if chat_sender is not UNSET:
            field_dict["ChatSender"] = chat_sender
        if secret_id is not UNSET:
            field_dict["SecretId"] = secret_id
        if webhook_path is not UNSET:
            field_dict["WebhookPath"] = webhook_path
        if created_by_user_id is not UNSET:
            field_dict["CreatedByUserId"] = created_by_user_id
        if updated_by_user_id is not UNSET:
            field_dict["UpdatedByUserId"] = updated_by_user_id
        if last_fired_utc is not UNSET:
            field_dict["LastFiredUtc"] = last_fired_utc
        if last_outcome is not UNSET:
            field_dict["LastOutcome"] = last_outcome

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.trigger_label_mapping import TriggerLabelMapping  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        name = d.pop("Name")

        kind = TriggerKindEnum(d.pop("Kind"))

        enabled = d.pop("Enabled")

        target_kind = TriggerTargetKindEnum(d.pop("TargetKind"))

        employee_id = d.pop("EmployeeId")

        authority_kinds = []
        _authority_kinds = d.pop("AuthorityKinds")
        for authority_kinds_item_data in _authority_kinds:
            authority_kinds_item = AuthorityKindEnum(authority_kinds_item_data)

            authority_kinds.append(authority_kinds_item)

        event_types = cast(list[str], d.pop("EventTypes"))

        label_mappings = []
        _label_mappings = d.pop("LabelMappings")
        for label_mappings_item_data in _label_mappings:
            label_mappings_item = TriggerLabelMapping.from_dict(label_mappings_item_data)

            label_mappings.append(label_mappings_item)

        has_signing_secret = d.pop("HasSigningSecret")

        rate_per_minute = d.pop("RatePerMinute")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_standing_order_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        standing_order_id = _parse_standing_order_id(d.pop("StandingOrderId", UNSET))

        def _parse_pipeline_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pipeline_id = _parse_pipeline_id(d.pop("PipelineId", UNSET))

        def _parse_work_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        work_employee_id = _parse_work_employee_id(d.pop("WorkEmployeeId", UNSET))

        def _parse_work_duty(data: object) -> DutyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                work_duty_type_0 = DutyEnum(data)

                return work_duty_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DutyEnum | None | Unset, data)

        work_duty = _parse_work_duty(d.pop("WorkDuty", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_intake_action(data: object) -> None | TriggerIntakeActionEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                intake_action_type_0 = TriggerIntakeActionEnum(data)

                return intake_action_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | TriggerIntakeActionEnum | Unset, data)

        intake_action = _parse_intake_action(d.pop("IntakeAction", UNSET))

        def _parse_filter_(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        filter_ = _parse_filter_(d.pop("Filter", UNSET))

        def _parse_chat_link_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        chat_link_id = _parse_chat_link_id(d.pop("ChatLinkId", UNSET))

        def _parse_chat_sender(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        chat_sender = _parse_chat_sender(d.pop("ChatSender", UNSET))

        def _parse_secret_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        secret_id = _parse_secret_id(d.pop("SecretId", UNSET))

        def _parse_webhook_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        webhook_path = _parse_webhook_path(d.pop("WebhookPath", UNSET))

        def _parse_created_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        created_by_user_id = _parse_created_by_user_id(d.pop("CreatedByUserId", UNSET))

        def _parse_updated_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        updated_by_user_id = _parse_updated_by_user_id(d.pop("UpdatedByUserId", UNSET))

        def _parse_last_fired_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_fired_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_fired_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_fired_utc = _parse_last_fired_utc(d.pop("LastFiredUtc", UNSET))

        def _parse_last_outcome(data: object) -> None | TriggerFireOutcomeEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_outcome_type_0 = TriggerFireOutcomeEnum(data)

                return last_outcome_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | TriggerFireOutcomeEnum | Unset, data)

        last_outcome = _parse_last_outcome(d.pop("LastOutcome", UNSET))

        trigger = cls(
            id=id,
            tenant_id=tenant_id,
            name=name,
            kind=kind,
            enabled=enabled,
            target_kind=target_kind,
            employee_id=employee_id,
            authority_kinds=authority_kinds,
            event_types=event_types,
            label_mappings=label_mappings,
            has_signing_secret=has_signing_secret,
            rate_per_minute=rate_per_minute,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            standing_order_id=standing_order_id,
            pipeline_id=pipeline_id,
            work_employee_id=work_employee_id,
            work_duty=work_duty,
            vessel_id=vessel_id,
            intake_action=intake_action,
            filter_=filter_,
            chat_link_id=chat_link_id,
            chat_sender=chat_sender,
            secret_id=secret_id,
            webhook_path=webhook_path,
            created_by_user_id=created_by_user_id,
            updated_by_user_id=updated_by_user_id,
            last_fired_utc=last_fired_utc,
            last_outcome=last_outcome,
        )

        trigger.additional_properties = d
        return trigger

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
