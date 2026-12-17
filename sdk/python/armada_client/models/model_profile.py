from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.model_profile_capabilities import ModelProfileCapabilities
    from ..models.model_profile_identity import ModelProfileIdentity
    from ..models.model_profile_measured import ModelProfileMeasured
    from ..models.model_profile_recovery import ModelProfileRecovery
    from ..models.model_profile_rendering import ModelProfileRendering
    from ..models.model_profile_revision import ModelProfileRevision
    from ..models.model_profile_speed import ModelProfileSpeed
    from ..models.model_profile_tiering import ModelProfileTiering
    from ..models.model_profile_timeouts import ModelProfileTimeouts
    from ..models.recovery_policy import RecoveryPolicy
    from ..models.timeout_policy import TimeoutPolicy


T = TypeVar("T", bound="ModelProfile")

_WIRE_NAMES = camel_names(
    "Id",
    "Identity",
    "Capabilities",
    "Rendering",
    "Recovery",
    "Tiering",
    "Timeouts",
    "Speed",
    "Revisions",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "EffectiveRecovery",
    "EffectiveTimeouts",
    "Notes",
    "Measured",
)


@_attrs_define
class ModelProfile:
    """
    Attributes:
        id (str):
        identity (ModelProfileIdentity):
        capabilities (ModelProfileCapabilities):
        rendering (ModelProfileRendering):
        recovery (ModelProfileRecovery):
        tiering (ModelProfileTiering):
        timeouts (ModelProfileTimeouts):
        speed (ModelProfileSpeed):
        revisions (list[ModelProfileRevision]):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        effective_recovery (None | RecoveryPolicy | Unset):
        effective_timeouts (None | TimeoutPolicy | Unset):
        notes (None | str | Unset):
        measured (ModelProfileMeasured | None | Unset):
    """

    id: str
    identity: ModelProfileIdentity
    capabilities: ModelProfileCapabilities
    rendering: ModelProfileRendering
    recovery: ModelProfileRecovery
    tiering: ModelProfileTiering
    timeouts: ModelProfileTimeouts
    speed: ModelProfileSpeed
    revisions: list[ModelProfileRevision]
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    effective_recovery: None | RecoveryPolicy | Unset = UNSET
    effective_timeouts: None | TimeoutPolicy | Unset = UNSET
    notes: None | str | Unset = UNSET
    measured: ModelProfileMeasured | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.model_profile_measured import ModelProfileMeasured  # noqa: PLC0415
        from ..models.recovery_policy import RecoveryPolicy  # noqa: PLC0415
        from ..models.timeout_policy import TimeoutPolicy  # noqa: PLC0415

        id = self.id

        identity = self.identity.to_dict()

        capabilities = self.capabilities.to_dict()

        rendering = self.rendering.to_dict()

        recovery = self.recovery.to_dict()

        tiering = self.tiering.to_dict()

        timeouts = self.timeouts.to_dict()

        speed = self.speed.to_dict()

        revisions = []
        for revisions_item_data in self.revisions:
            revisions_item = revisions_item_data.to_dict()
            revisions.append(revisions_item)

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        effective_recovery: dict[str, Any] | None | Unset
        if isinstance(self.effective_recovery, Unset):
            effective_recovery = UNSET
        elif isinstance(self.effective_recovery, RecoveryPolicy):
            effective_recovery = self.effective_recovery.to_dict()
        else:
            effective_recovery = self.effective_recovery

        effective_timeouts: dict[str, Any] | None | Unset
        if isinstance(self.effective_timeouts, Unset):
            effective_timeouts = UNSET
        elif isinstance(self.effective_timeouts, TimeoutPolicy):
            effective_timeouts = self.effective_timeouts.to_dict()
        else:
            effective_timeouts = self.effective_timeouts

        notes: None | str | Unset
        if isinstance(self.notes, Unset):
            notes = UNSET
        else:
            notes = self.notes

        measured: dict[str, Any] | None | Unset
        if isinstance(self.measured, Unset):
            measured = UNSET
        elif isinstance(self.measured, ModelProfileMeasured):
            measured = self.measured.to_dict()
        else:
            measured = self.measured

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Identity": identity,
                "Capabilities": capabilities,
                "Rendering": rendering,
                "Recovery": recovery,
                "Tiering": tiering,
                "Timeouts": timeouts,
                "Speed": speed,
                "Revisions": revisions,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if effective_recovery is not UNSET:
            field_dict["EffectiveRecovery"] = effective_recovery
        if effective_timeouts is not UNSET:
            field_dict["EffectiveTimeouts"] = effective_timeouts
        if notes is not UNSET:
            field_dict["Notes"] = notes
        if measured is not UNSET:
            field_dict["Measured"] = measured

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.model_profile_capabilities import ModelProfileCapabilities  # noqa: PLC0415
        from ..models.model_profile_identity import ModelProfileIdentity  # noqa: PLC0415
        from ..models.model_profile_measured import ModelProfileMeasured  # noqa: PLC0415
        from ..models.model_profile_recovery import ModelProfileRecovery  # noqa: PLC0415
        from ..models.model_profile_rendering import ModelProfileRendering  # noqa: PLC0415
        from ..models.model_profile_revision import ModelProfileRevision  # noqa: PLC0415
        from ..models.model_profile_speed import ModelProfileSpeed  # noqa: PLC0415
        from ..models.model_profile_tiering import ModelProfileTiering  # noqa: PLC0415
        from ..models.model_profile_timeouts import ModelProfileTimeouts  # noqa: PLC0415
        from ..models.recovery_policy import RecoveryPolicy  # noqa: PLC0415
        from ..models.timeout_policy import TimeoutPolicy  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        identity = ModelProfileIdentity.from_dict(d.pop("Identity"))

        capabilities = ModelProfileCapabilities.from_dict(d.pop("Capabilities"))

        rendering = ModelProfileRendering.from_dict(d.pop("Rendering"))

        recovery = ModelProfileRecovery.from_dict(d.pop("Recovery"))

        tiering = ModelProfileTiering.from_dict(d.pop("Tiering"))

        timeouts = ModelProfileTimeouts.from_dict(d.pop("Timeouts"))

        speed = ModelProfileSpeed.from_dict(d.pop("Speed"))

        revisions = []
        _revisions = d.pop("Revisions")
        for revisions_item_data in _revisions:
            revisions_item = ModelProfileRevision.from_dict(revisions_item_data)

            revisions.append(revisions_item)

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_effective_recovery(data: object) -> None | RecoveryPolicy | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                effective_recovery_type_0 = RecoveryPolicy.from_dict(data)

                return effective_recovery_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RecoveryPolicy | Unset, data)

        effective_recovery = _parse_effective_recovery(d.pop("EffectiveRecovery", UNSET))

        def _parse_effective_timeouts(data: object) -> None | TimeoutPolicy | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                effective_timeouts_type_0 = TimeoutPolicy.from_dict(data)

                return effective_timeouts_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | TimeoutPolicy | Unset, data)

        effective_timeouts = _parse_effective_timeouts(d.pop("EffectiveTimeouts", UNSET))

        def _parse_notes(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        notes = _parse_notes(d.pop("Notes", UNSET))

        def _parse_measured(data: object) -> ModelProfileMeasured | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                measured_type_0 = ModelProfileMeasured.from_dict(data)

                return measured_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ModelProfileMeasured | None | Unset, data)

        measured = _parse_measured(d.pop("Measured", UNSET))

        model_profile = cls(
            id=id,
            identity=identity,
            capabilities=capabilities,
            rendering=rendering,
            recovery=recovery,
            tiering=tiering,
            timeouts=timeouts,
            speed=speed,
            revisions=revisions,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            effective_recovery=effective_recovery,
            effective_timeouts=effective_timeouts,
            notes=notes,
            measured=measured,
        )

        model_profile.additional_properties = d
        return model_profile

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
